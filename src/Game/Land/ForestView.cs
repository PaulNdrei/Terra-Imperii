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
    // The side of the smallest tile, in metres. Each other tile has some of them on a side.
    private const float Tile = 64;

    private static readonly StringName Leaves = "leaves";
    private static readonly StringName Thinning = "thinning leaves";
    private static readonly StringName Limbs = "limbs";

    // The distances where a near tree changes its detail, and where a far one comes in its place. The first two have many
    // leaves, and the most triangles.
    private static readonly float[] Limits = [NearLeaves.Whole, NearLeaves.End, 105, 225, FarFrom];

    // At these two distances, a tree is about 19 and 9 pixels high on a screen of 900 lines.
    private const float FarFrom = 500;
    private const float SpeckFrom = 1000;

    // A simple shape makes the shadow, because the sun draws each shadow up to four times. From the first distance on it
    // is simpler, and from the second one it is one ball.
    private const float ShadowChange = 60;
    private const float ShadowLimit = 240;

    private readonly SimWorld _world;
    private readonly Relief _relief;
    private readonly DetailWatch _watch;
    private readonly DetailShape[][][] _details = new DetailShape[Enum.GetValues<TreeShape>().Length][][];
    private readonly DetailShape[][][] _shadows = new DetailShape[Enum.GetValues<TreeShape>().Length][][];
    private readonly DetailShape[][][] _farShadows = new DetailShape[Enum.GetValues<TreeShape>().Length][][];
    private readonly DetailShape[][][] _far = new DetailShape[Enum.GetValues<TreeShape>().Length][][];
    private readonly Layer[] _layers;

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
            for (var detail = 0; detail < TreeMeshes.Details; detail++)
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
            _details[(int)shape] = [.. details[..(TreeMeshes.Far + 1)], []];
            _far[(int)shape] = [[], .. details[(TreeMeshes.Far + 1)..]];
            _shadows[(int)shape] =
            [
                [new(TreeMeshes.Make(shape, TreeMeshes.Shadow), material, Shadow: GeometryInstance3D.ShadowCastingSetting.ShadowsOnly)],
                [new(TreeMeshes.Make(shape, TreeMeshes.MiddleShadow), material, Shadow: GeometryInstance3D.ShadowCastingSetting.ShadowsOnly)],
                [],
            ];
            _farShadows[(int)shape] =
            [
                [],
                [new(details[TreeMeshes.Far][0].Mesh, material, Shadow: GeometryInstance3D.ShadowCastingSetting.ShadowsOnly)],
            ];
        }
        _layers = Layers();
        foreach (var (layer, _, trees, _) in Changes([.. country], Layers()))
        {
            AddChild(new TreeTile(this, trees, layer.Make));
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
        foreach (var (layer, key, here, mark) in Changes(Trees, _layers))
        {
            var old = layer.Tiles.GetValueOrDefault(key).Node;
            if (old is not null)
            {
                if (layer == _layers[0])
                {
                    var left = here.Select(tree => tree.Id).ToHashSet();
                    foreach (var tree in old.Trees.Where(tree => !left.Contains(tree.Id)))
                    {
                        _last[tree.Id] = old.DetailOf(tree) ?? 0;
                    }
                }
                old.QueueFree();
            }
            Put(layer, key, mark, new TreeTile(this, here, layer.Make, old));
        }
        Changed?.Invoke();
    }

    /// <summary>The first trees of the rules. Another thread makes them.</summary>
    public IEnumerable<WorkStep> Begin()
    {
        _shown = _world.Revision<Tree>();
        ShowWinter(Winter());
        var making = Task.Run(() =>
        {
            var trees = PlantedTrees.OfWorld(_world);
            return (trees, Changes(trees, _layers).AsParallel().Select(tile => (tile.Layer, tile.Key, tile.Mark, Node: new TreeTile(this, tile.Trees, tile.Layer.Make))).ToList());
        });
        yield return new(LoadingBar.Land, making);
        (Trees, var tiles) = making.Result;
        foreach (var (layer, key, mark, node) in tiles)
        {
            Put(layer, key, mark, node);
            yield return LoadingBar.Land;
        }
    }

    // The sun draws a tile up to four times, so the near shadows have the smallest ones. The eye sees thousands of far trees at
    // one time. They are cheap, but each tile is a draw call for each shape. So the far trees have the largest tiles.
    private Layer[] Layers() => [new(3, Near), new(8, Far), new(1, NearShadows), new(2, FarShadows)];

    private static int Part(float value, float side) => Mathf.FloorToInt(value / side);

    private void Put(Layer layer, (int, int) key, long mark, TreeTile node)
    {
        AddChild(node);
        layer.Tiles[key] = (mark, node);
    }

    // The tiles whose trees are not the same as before.
    private static IEnumerable<(Layer Layer, (int, int) Key, List<PlantedTree> Trees, long Mark)> Changes(List<PlantedTree> trees, Layer[] layers)
    {
        var small = trees.GroupBy(tree => (Part(tree.X, Tile), Part(tree.Z, Tile))).ToDictionary(tile => tile.Key, tile => tile.ToList());
        foreach (var layer in layers)
        {
            var now = small.GroupBy(tile => (Part(tile.Key.Item1, layer.Together), Part(tile.Key.Item2, layer.Together)))
                .ToDictionary(tile => tile.Key, tile => tile.SelectMany(part => part.Value).ToList());
            foreach (var key in layer.Tiles.Keys.Union(now.Keys).ToList())
            {
                var here = now.GetValueOrDefault(key, []);
                var mark = here.Aggregate(17L, (sum, tree) => unchecked((sum * 31) + tree.Id));
                if (!layer.Tiles.TryGetValue(key, out var old) || old.Mark != mark)
                {
                    yield return (layer, key, here, mark);
                }
            }
        }
    }

    /// <summary>The shapes of one detail: the crown with its trunk, and then the limbs and the thin crown of a
    /// tree that is bare in winter.</summary>
    public DetailShape[] ShapesOf(TreeShape shape, int detail) => _details[(int)shape][detail];

    /// <summary>
    /// The detail that a tree shows, or the last one that it had when it is gone. The distance alone is not enough,
    /// because a tree near a limit keeps the detail that it had before.
    /// </summary>
    public int DetailOf(PlantedTree tree, float distance)
    {
        var near = _layers[0];
        var tile = (Part(Part(tree.X, Tile), near.Together), Part(Part(tree.Z, Tile), near.Together));
        var shown = _last.Remove(tree.Id, out var last) ? last : near.Tiles.GetValueOrDefault(tile).Node?.DetailOf(tree);
        return shown ?? Limits.Count(limit => distance > limit * Picture.Details.PlantReach);
    }

    /// <summary>The simple shape that makes the shadow of a near tree.</summary>
    public Mesh ShadowOf(TreeShape shape) => _shadows[(int)shape][0][0].Mesh;

    /// <summary>
    /// Trees of one shape: the near ones, the far ones and the shadows of both. They go on with the changes of the older copies
    /// whose place they take.
    /// </summary>
    public DetailCopies[] Copies(TreeShape shape, IReadOnlyList<Copy> copies, DetailCopies[]? old = null) =>
        [Near(shape, copies, old?[0]), Far(shape, copies, old?[1]), NearShadows(shape, copies, old?[2]), FarShadows(shape, copies, old?[3])];

    // A tree of the last near detail costs almost nothing, so the ones beside the picture can stay.
    private DetailCopies Near(TreeShape shape, IReadOnlyList<Copy> copies, DetailCopies? old) =>
        GoOn(old, new(_watch, copies, _details[(int)shape], Limits, Largest(shape), cheap: TreeMeshes.Far) { IsShown = IsShown, HasPartner = true });

    private DetailCopies Far(TreeShape shape, IReadOnlyList<Copy> copies, DetailCopies? old) =>
        GoOn(old, new(_watch, copies, _far[(int)shape], [FarFrom, SpeckFrom], Largest(shape), cheap: 0) { HasPartner = true });

    private DetailCopies NearShadows(TreeShape shape, IReadOnlyList<Copy> copies, DetailCopies? old) =>
        GoOn(old, new(_watch, copies, _shadows[(int)shape], [ShadowChange, ShadowLimit], Largest(shape)));

    private DetailCopies FarShadows(TreeShape shape, IReadOnlyList<Copy> copies, DetailCopies? old) =>
        GoOn(old, new(_watch, copies, _farShadows[(int)shape], [ShadowLimit], Largest(shape)));

    private Mesh Largest(TreeShape shape) => _details[(int)shape][0][0].Mesh;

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

    private delegate DetailCopies MakeCopies(TreeShape shape, IReadOnlyList<Copy> copies, DetailCopies? old);

    // One kind of copies of all trees, in tiles.
    private sealed record Layer(int Together, MakeCopies Make)
    {
        public Dictionary<(int, int), (long Mark, TreeTile Node)> Tiles { get; } = [];
    }

    // The trees of one square of the land.
    private sealed partial class TreeTile : Node3D
    {
        private readonly Dictionary<TreeShape, DetailCopies> _shapes = [];
        private readonly ForestView _forest = null!;

        public TreeTile()
        {
        }

        public TreeTile(ForestView forest, List<PlantedTree> trees, MakeCopies make, TreeTile? old = null)
        {
            (_forest, Trees) = (forest, trees);
            foreach (var group in trees.GroupBy(tree => tree.Shape))
            {
                AddChild(_shapes[group.Key] = make(group.Key, [.. group.Select(forest.CopyOf)], old?._shapes.GetValueOrDefault(group.Key)));
            }
        }

        public List<PlantedTree> Trees { get; } = [];

        public int? DetailOf(PlantedTree tree) => _shapes.GetValueOrDefault(tree.Shape)?.DetailAt(_forest.CopyOf(tree).Place);
    }
}
