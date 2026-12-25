using Godot;
using Terra.Game.Shell;
using Terra.Play.Loading;
using Terra.Sim.Terrain;
using Tree = Terra.Sim.Terrain.Tree;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Land;

/// <summary>
/// Draws every tree, in square tiles. When the rules remove a tree, only its tile is made again.
/// </summary>
internal sealed partial class ForestView : Node3D
{
    private const float Tile = 64;

    private static readonly StringName Leaves = "leaves";
    private static readonly StringName Thinning = "thinning leaves";
    private static readonly StringName Limbs = "limbs";

    // The distances where a tree changes its detail. The first two have many leaves, and the most triangles.
    private static readonly float[] Limits = [NearLeaves.Whole, NearLeaves.End, 105, 225];

    // A simple shape makes the shadow, because the sun draws each shadow up to four times. From here it is one ball.
    private const float ShadowLimit = 240;

    private readonly SimWorld _world;
    private readonly Relief _relief;
    private readonly DetailWatch _watch;
    private readonly DetailShape[][][] _details = new DetailShape[Enum.GetValues<TreeShape>().Length][][];
    private readonly DetailShape[][][] _shadows = new DetailShape[Enum.GetValues<TreeShape>().Length][][];
    private readonly Dictionary<(int, int), (long Mark, TreeTile Node)> _tiles = [];

    // The last detail of each tree that is not in a tile any more, by its number.
    private readonly Dictionary<int, int> _last = [];
    private long _shown = -1;
    private (bool Crown, bool Thinning, bool Limbs) _parts = BareTrees.Shown(0);

    /// <param name="world">The trees of the rules.</param>
    /// <param name="relief">The shape of the land.</param>
    /// <param name="watch">It gives the camera to the trees.</param>
    /// <param name="material">The look of a tree.</param>
    /// <param name="near">The same look, for a tree that can hide the city from the camera.</param>
    /// <param name="changing">The same look, for a tree that changes its detail now.</param>
    /// <param name="thinning">The same look, for a tree that loses its leaves now.</param>
    /// <param name="country">The trees outside the map.</param>
    public ForestView(SimWorld world, Relief relief, DetailWatch watch, Material material, Material near, Material changing, Material thinning, IEnumerable<PlantedTree> country)
    {
        (_world, _relief, _watch) = (world, relief, watch);
        foreach (var shape in Enum.GetValues<TreeShape>())
        {
            var details = new DetailShape[TreeMeshes.Details][];
            for (var detail = 0; detail < details.Length; detail++)
            {
                var paint = detail <= 1 ? near : material;
                var leaves = new DetailShape(TreeMeshes.Make(shape, detail), paint, changing);
                details[detail] = BareTrees.Is(shape) && detail < BareTrees.Details
                    ?
                    [
                        leaves with { Group = Leaves },
                        new(BareTrees.Make(shape, detail), paint, changing, Group: Limbs),
                        new(leaves.Mesh, thinning, thinning, Group: Thinning),
                    ]
                    : [leaves];
            }
            _details[(int)shape] = details;
            _shadows[(int)shape] =
            [
                [new(TreeMeshes.Make(shape, TreeMeshes.Shadow), material, Shadow: GeometryInstance3D.ShadowCastingSetting.ShadowsOnly)],
                [new(details[^1][0].Mesh, material, Shadow: GeometryInstance3D.ShadowCastingSetting.ShadowsOnly)],
            ];
        }
        foreach (var tile in country.GroupBy(tree => (Mathf.FloorToInt(tree.X / (2 * Tile)), Mathf.FloorToInt(tree.Z / (2 * Tile)))))
        {
            AddChild(new TreeTile(this, [.. tile]));
        }
    }

    /// <summary>The trees that the rules have now.</summary>
    public List<PlantedTree> Trees { get; private set; } = [];

    /// <summary>The strength of the winter now.</summary>
    public Func<float> Winter { get; init; } = () => 0;

    /// <summary>The trees are different from the frame before.</summary>
    public event Action? Changed;

    // Changes the shape of the near trees with the strength of the winter, from 0 to 1. While the leaves go away, a tree
    // has its limbs and a crown with holes. Before and after that, the card draws only one shape.
    private void ShowWinter(float winter)
    {
        var parts = BareTrees.Shown(winter);
        if (parts == _parts)
        {
            return;
        }
        _parts = parts;
        foreach (var group in (StringName[])[Leaves, Thinning, Limbs])
        {
            foreach (var tree in GetTree().GetNodesInGroup(group).OfType<Node3D>())
            {
                tree.Visible = IsShown(group);
            }
        }
    }

    private bool IsShown(StringName part) => part == Leaves ? _parts.Crown : part == Thinning ? _parts.Thinning : _parts.Limbs;

    public override void _Process(double delta)
    {
        ShowWinter(Winter());
        var revision = _world.Revision<Tree>();
        if (revision == _shown)
        {
            return;
        }
        _shown = revision;
        Trees = PlantedTrees.OfWorld(_world);
        var now = Trees.GroupBy(TileOf).ToDictionary(tile => tile.Key, tile => tile.ToList());
        foreach (var key in _tiles.Keys.Union(now.Keys).ToList())
        {
            var trees = now.GetValueOrDefault(key, []);
            var mark = MarkOf(trees);
            if (_tiles.TryGetValue(key, out var old))
            {
                if (old.Mark == mark)
                {
                    continue;
                }
                var left = trees.Select(tree => tree.Id).ToHashSet();
                foreach (var tree in old.Node.Trees.Where(tree => !left.Contains(tree.Id)))
                {
                    _last[tree.Id] = old.Node.DetailOf(tree) ?? 0;
                }
                old.Node.QueueFree();
            }
            var node = new TreeTile(this, trees, old.Node);
            AddChild(node);
            _tiles[key] = (mark, node);
        }
        Changed?.Invoke();
    }

    // Another number for other trees.
    private static long MarkOf(List<PlantedTree> trees) => trees.Aggregate(17L, (sum, tree) => unchecked((sum * 31) + tree.Id));

    /// <summary>The first trees of the rules. Another thread makes them.</summary>
    public IEnumerable<WorkStep> Begin()
    {
        _shown = _world.Revision<Tree>();
        ShowWinter(Winter());
        var making = Task.Run(() =>
        {
            var trees = PlantedTrees.OfWorld(_world);
            return (trees, trees.GroupBy(TileOf).AsParallel().Select(tile => (tile.Key, Trees: tile.ToList())).Select(tile => (tile.Key, Mark: MarkOf(tile.Trees), Node: new TreeTile(this, tile.Trees))).ToList());
        });
        yield return new(LoadingBar.Land, making);
        (Trees, var tiles) = making.Result;
        foreach (var (key, mark, node) in tiles)
        {
            AddChild(node);
            _tiles[key] = (mark, node);
            yield return LoadingBar.Land;
        }
    }

    private static (int, int) TileOf(PlantedTree tree) => (Mathf.FloorToInt(tree.X / Tile), Mathf.FloorToInt(tree.Z / Tile));

    /// <summary>The shapes of one detail: the crown with its trunk, and then the limbs and the thin crown of a
    /// tree that is bare in winter.</summary>
    public DetailShape[] ShapesOf(TreeShape shape, int detail) => _details[(int)shape][detail];

    /// <summary>
    /// The detail that a tree shows, or the last one that it had when it is gone. The distance alone is not enough,
    /// because a tree near a limit keeps the detail that it had before.
    /// </summary>
    public int DetailOf(PlantedTree tree, float distance)
    {
        var shown = _last.Remove(tree.Id, out var last) ? last : _tiles.GetValueOrDefault(TileOf(tree)).Node?.DetailOf(tree);
        return shown ?? Limits.Count(limit => distance > limit * Picture.Details.PlantReach);
    }

    /// <summary>The simple shape that makes the shadow of a near tree.</summary>
    public Mesh ShadowOf(TreeShape shape) => _shadows[(int)shape][0][0].Mesh;

    /// <summary>
    /// Trees of one shape: first the ones that the eye sees, then their shadows. They go on with the changes of the older
    /// copies whose place they take.
    /// </summary>
    public DetailCopies[] Copies(TreeShape shape, IReadOnlyList<Copy> copies, DetailCopies[]? old = null)
    {
        var largest = _details[(int)shape][0][0].Mesh;
        DetailCopies[] made =
        [
            new(_watch, copies, _details[(int)shape], Limits, largest) { IsShown = IsShown },
            new(_watch, copies, _shadows[(int)shape], [ShadowLimit], largest),
        ];
        for (var i = 0; i < made.Length && old is not null; i++)
        {
            made[i].Keep(old[i]);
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

    // The trees of one square of the land.
    private sealed partial class TreeTile : Node3D
    {
        private readonly Dictionary<TreeShape, DetailCopies[]> _shapes = [];
        private readonly ForestView _forest = null!;

        public TreeTile()
        {
        }

        public TreeTile(ForestView forest, List<PlantedTree> trees, TreeTile? old = null)
        {
            (_forest, Trees) = (forest, trees);
            foreach (var group in trees.GroupBy(tree => tree.Shape))
            {
                var parts = _shapes[group.Key] = forest.Copies(group.Key, [.. group.Select(forest.CopyOf)], old?._shapes.GetValueOrDefault(group.Key));
                Array.ForEach(parts, part => AddChild(part));
            }
        }

        public List<PlantedTree> Trees { get; } = [];

        public int? DetailOf(PlantedTree tree) => _shapes.GetValueOrDefault(tree.Shape)?[0].DetailAt(_forest.CopyOf(tree).Place);
    }
}
