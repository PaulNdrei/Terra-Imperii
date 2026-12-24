using Godot;
using Terra.Sim.Terrain;
using Tree = Terra.Sim.Terrain.Tree;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Land;

/// <summary>
/// Draws every tree, in square tiles. When the rules remove a tree, only its tile is made again.
/// </summary>
internal sealed partial class ForestView : Node3D
{
    // The sun draws a tile up to four times, so the shadows have small ones. The eye sees thousands of far trees at one
    // time, so their tiles are larger: each one is a draw call.
    private const float ShadowTile = 64;
    private const int Together = 3;
    private const float Tile = Together * ShadowTile;

    private static readonly StringName Leaves = "leaves";
    private static readonly StringName Limbs = "limbs";

    // The distances where a tree changes its detail. At the last two, a tree is about 17 and
    // 9 pixels high on a screen of 900 lines.
    private static readonly float[] Limits = [48, 105, 225, 550, 1100];

    // A tree of this detail costs almost nothing, so the ones beside the picture can stay.
    private const int Cheap = TreeMeshes.Far;

    // A simple shape makes the shadow, because the sun draws each shadow up to four times. From here it is one ball.
    private const float ShadowLimit = 240;

    private readonly SimWorld _world;
    private readonly Relief _relief;
    private readonly DetailWatch _watch;
    private readonly DetailShape[][][] _details = new DetailShape[Enum.GetValues<TreeShape>().Length][][];
    private readonly DetailShape[][][] _shadows = new DetailShape[Enum.GetValues<TreeShape>().Length][][];
    private readonly Dictionary<(int, int), (long Mark, TreeTile Node)> _tiles = [];
    private readonly Dictionary<(int, int), (long Mark, TreeTile Node)> _shadowTiles = [];
    private long _shown = -1;
    private bool _hasLeaves = true;
    private bool _hasLimbs = true;

    /// <param name="world">The trees of the rules.</param>
    /// <param name="relief">The shape of the land.</param>
    /// <param name="watch">It gives the camera to the trees.</param>
    /// <param name="material">The look of a tree.</param>
    /// <param name="near">The same look, for a tree that can hide the city from the camera.</param>
    /// <param name="changing">The same look, for a tree that changes its detail now.</param>
    /// <param name="country">The trees outside the map.</param>
    public ForestView(SimWorld world, Relief relief, DetailWatch watch, Material material, Material near, Material changing, IEnumerable<PlantedTree> country)
    {
        (_world, _relief, _watch) = (world, relief, watch);
        foreach (var shape in Enum.GetValues<TreeShape>())
        {
            var details = new DetailShape[TreeMeshes.Details][];
            for (var detail = 0; detail < details.Length; detail++)
            {
                var paint = detail == 0 ? near : material;
                var leaves = new DetailShape(TreeMeshes.Make(shape, detail), paint, changing);
                details[detail] = BareTrees.Is(shape) && detail < BareTrees.Details
                    ? [leaves with { Group = Leaves }, new(BareTrees.Make(shape, detail), paint, changing, Group: Limbs)]
                    : [leaves];
            }
            _details[(int)shape] = details;
            _shadows[(int)shape] =
            [
                [new(TreeMeshes.Make(shape, TreeMeshes.Shadow), material, Shadow: GeometryInstance3D.ShadowCastingSetting.ShadowsOnly)],
                [new(details[TreeMeshes.Far][0].Mesh, material, Shadow: GeometryInstance3D.ShadowCastingSetting.ShadowsOnly)],
            ];
        }
        foreach (var tile in country.GroupBy(TileOf(Tile)))
        {
            AddChild(new TreeTile(this, [.. tile], Copies));
        }
    }

    /// <summary>The trees that the rules have now.</summary>
    public List<PlantedTree> Trees { get; private set; } = [];

    /// <summary>The strength of the winter now.</summary>
    public Func<float> Winter { get; init; } = () => 0;

    /// <summary>The trees are different from the frame before.</summary>
    public event Action? Changed;

    // Changes the shape of the near trees with the strength of the winter, from 0 to 1. While the leaves go away, a tree
    // has both shapes. Before and after that, the card draws only one.
    private void ShowWinter(float winter)
    {
        var (leaves, limbs) = (winter < 0.995f, winter > 0.005f);
        if ((leaves, limbs) == (_hasLeaves, _hasLimbs))
        {
            return;
        }
        (_hasLeaves, _hasLimbs) = (leaves, limbs);
        foreach (var tree in GetTree().GetNodesInGroup(Leaves).OfType<Node3D>())
        {
            tree.Visible = leaves;
        }
        foreach (var tree in GetTree().GetNodesInGroup(Limbs).OfType<Node3D>())
        {
            tree.Visible = limbs;
        }
    }

    public override void _Process(double delta)
    {
        ShowWinter(Winter());
        var revision = _world.Revision<Tree>();
        if (revision == _shown)
        {
            return;
        }
        var isFirst = _shown < 0;
        _shown = revision;
        Trees = PlantedTrees.OfWorld(_world);
        var small = Trees.GroupBy(TileOf(ShadowTile)).ToDictionary(tile => tile.Key, tile => tile.ToList());
        var large = small.GroupBy(tile => (Mathf.FloorToInt(tile.Key.Item1 / (float)Together), Mathf.FloorToInt(tile.Key.Item2 / (float)Together)))
            .ToDictionary(tile => tile.Key, tile => tile.SelectMany(part => part.Value).ToList());
        Show(_tiles, large, (shape, copies, old) => [Seen(shape, copies, old?[0])]);
        Show(_shadowTiles, small, (shape, copies, old) => [Shadows(shape, copies, old?[0])]);
        if (!isFirst)
        {
            Changed?.Invoke();
        }
    }

    // Makes each tile again whose trees are not the same as before.
    private void Show(Dictionary<(int, int), (long Mark, TreeTile Node)> tiles, Dictionary<(int, int), List<PlantedTree>> now, MakeCopies make)
    {
        foreach (var key in tiles.Keys.Union(now.Keys).ToList())
        {
            var trees = now.GetValueOrDefault(key, []);
            var mark = trees.Aggregate(17L, (sum, tree) => unchecked((sum * 31) + tree.Id));
            if (tiles.TryGetValue(key, out var old))
            {
                if (old.Mark == mark)
                {
                    continue;
                }
                old.Node.QueueFree();
            }
            var node = new TreeTile(this, trees, make, old.Node);
            AddChild(node);
            tiles[key] = (mark, node);
        }
    }

    private static Func<PlantedTree, (int, int)> TileOf(float side) => tree => (Mathf.FloorToInt(tree.X / side), Mathf.FloorToInt(tree.Z / side));

    /// <summary>The shapes of one detail: the crown with its trunk, and the limbs of a tree that is bare in winter.</summary>
    public DetailShape[] ShapesOf(TreeShape shape, int detail) => _details[(int)shape][detail];

    /// <summary>The simple shape that makes the shadow of a near tree.</summary>
    public Mesh ShadowOf(TreeShape shape) => _shadows[(int)shape][0][0].Mesh;

    /// <summary>
    /// Trees of one shape: first the ones that the eye sees, then their shadows. They go on with the changes of the older
    /// copies whose place they take.
    /// </summary>
    public DetailCopies[] Copies(TreeShape shape, IReadOnlyList<Copy> copies, DetailCopies[]? old = null) =>
        [Seen(shape, copies, old?[0]), Shadows(shape, copies, old?[1])];

    private DetailCopies Seen(TreeShape shape, IReadOnlyList<Copy> copies, DetailCopies? old) => GoOn(old, new(
        _watch, copies, _details[(int)shape], Limits, _details[(int)shape][0][0].Mesh, Cheap)
    { IsShown = part => part == Leaves ? _hasLeaves : _hasLimbs });

    private DetailCopies Shadows(TreeShape shape, IReadOnlyList<Copy> copies, DetailCopies? old) =>
        GoOn(old, new(_watch, copies, _shadows[(int)shape], [ShadowLimit], _details[(int)shape][0][0].Mesh));

    private static DetailCopies GoOn(DetailCopies? old, DetailCopies made)
    {
        if (old is not null)
        {
            made.Keep(old);
        }
        return made;
    }

    /// <summary>The place, the size and the tint of a tree.</summary>
    public Copy CopyOf(PlantedTree tree)
    {
        var (column, row) = (Mathf.FloorToInt(tree.X * 5), Mathf.FloorToInt(tree.Z * 5));
        var (light, warm) = (SoftNoise.Hash(column, row, 140), SoftNoise.Hash(column, row, 141));
        var group = SoftNoise.Smooth(tree.X / 34, tree.Z / 34, 142);
        var value = 0.84f + (light * 0.2f) + (group * 0.12f);
        var tint = new Color(value * (0.92f + (warm * 0.2f)), value, value * (1.02f - (warm * 0.2f)), 0.5f + (light * 0.5f));
        return new(
            new(tree.X, _relief.HeightAt(tree.X, tree.Z) - 0.1f, tree.Z),
            tree.Turn,
            new Vector3(1, tree.Stretch, 1) * tree.Size,
            tint);
    }

    private delegate DetailCopies[] MakeCopies(TreeShape shape, IReadOnlyList<Copy> copies, DetailCopies[]? old);

    // The trees of one square of the land.
    private sealed partial class TreeTile : Node3D
    {
        private readonly Dictionary<TreeShape, DetailCopies[]> _shapes = [];

        public TreeTile()
        {
        }

        public TreeTile(ForestView forest, List<PlantedTree> trees, MakeCopies make, TreeTile? old = null)
        {
            foreach (var group in trees.GroupBy(tree => tree.Shape))
            {
                var parts = _shapes[group.Key] = make(group.Key, [.. group.Select(forest.CopyOf)], old?._shapes.GetValueOrDefault(group.Key));
                Array.ForEach(parts, part => AddChild(part));
            }
        }
    }
}
