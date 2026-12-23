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
    private const float Tile = 64;

    private static readonly StringName Leaves = "leaves";
    private static readonly StringName Limbs = "limbs";

    // The distances where a tree changes its detail.
    private static readonly float[] Ranges = [0, 48, 105, 225, 0];

    // Nearer than this detail, a simple shape makes the shadow. The sun draws each shadow up to four times.
    private const int OwnShadow = 2;

    private readonly SimWorld _world;
    private readonly Relief _relief;
    private readonly Material _material;
    private readonly Material _near;
    private readonly Mesh[,] _meshes = new Mesh[Enum.GetValues<TreeShape>().Length, TreeMeshes.Shadow + 1];
    private readonly Mesh[,] _bare = new Mesh[Enum.GetValues<TreeShape>().Length, BareTrees.Details];
    private readonly Dictionary<(int, int), (long Mark, Node3D Node)> _tiles = [];
    private long _shown = -1;
    private bool _hasLeaves = true;
    private bool _hasLimbs = true;

    public ForestView(SimWorld world, Relief relief, Material material, Material near, IEnumerable<PlantedTree> country)
    {
        (_world, _relief, _material, _near) = (world, relief, material, near);
        foreach (var shape in Enum.GetValues<TreeShape>())
        {
            for (var detail = 0; detail <= TreeMeshes.Shadow; detail++)
            {
                _meshes[(int)shape, detail] = TreeMeshes.Make(shape, detail);
            }
            for (var detail = 0; BareTrees.Is(shape) && detail < BareTrees.Details; detail++)
            {
                _bare[(int)shape, detail] = BareTrees.Make(shape, detail);
            }
        }
        foreach (var tile in country.GroupBy(tree => (Mathf.FloorToInt(tree.X / (2 * Tile)), Mathf.FloorToInt(tree.Z / (2 * Tile)))))
        {
            AddChild(Plant([.. tile]));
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
        var now = Trees.GroupBy(TileOf).ToDictionary(tile => tile.Key, tile => tile.ToList());
        foreach (var key in _tiles.Keys.Union(now.Keys).ToList())
        {
            var trees = now.GetValueOrDefault(key, []);
            var mark = trees.Aggregate(17L, (sum, tree) => unchecked((sum * 31) + tree.Id));
            if (_tiles.TryGetValue(key, out var old))
            {
                if (old.Mark == mark)
                {
                    continue;
                }
                old.Node.QueueFree();
            }
            var node = Plant(trees);
            AddChild(node);
            _tiles[key] = (mark, node);
        }
        if (!isFirst)
        {
            Changed?.Invoke();
        }
    }

    private static (int, int) TileOf(PlantedTree tree) => (Mathf.FloorToInt(tree.X / Tile), Mathf.FloorToInt(tree.Z / Tile));

    private Node3D Plant(List<PlantedTree> trees)
    {
        var node = new Node3D();
        foreach (var group in trees.GroupBy(tree => tree.Shape))
        {
            var copies = group.Select(CopyOf).ToList();
            for (var detail = 0; detail < TreeMeshes.Details; detail++)
            {
                var shadow = detail < OwnShadow ? GeometryInstance3D.ShadowCastingSetting.Off : GeometryInstance3D.ShadowCastingSetting.On;
                Node3D Copies(Mesh mesh) => Scatter.Make(mesh, detail == 0 ? _near : _material, copies, Ranges[detail], Ranges[detail + 1], shadow, _meshes[(int)group.Key, 0]);
                var tree = Copies(_meshes[(int)group.Key, detail]);
                node.AddChild(tree);
                if (_bare[(int)group.Key, Math.Min(detail, BareTrees.Details - 1)] is { } mesh && detail < BareTrees.Details)
                {
                    var bare = Copies(mesh);
                    tree.AddToGroup(Leaves);
                    bare.AddToGroup(Limbs);
                    (tree.Visible, bare.Visible) = (_hasLeaves, _hasLimbs);
                    node.AddChild(bare);
                }
            }
            node.AddChild(Scatter.Make(
                _meshes[(int)group.Key, TreeMeshes.Shadow], _material, copies, 0, Ranges[OwnShadow], GeometryInstance3D.ShadowCastingSetting.ShadowsOnly, _meshes[(int)group.Key, 0]));
        }
        return node;
    }

    private Copy CopyOf(PlantedTree tree)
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
}
