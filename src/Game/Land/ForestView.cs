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

    // The distances where a tree changes its detail.
    private static readonly float[] Ranges = [0, 60, 155, 330, 0];

    private readonly SimWorld _world;
    private readonly Relief _relief;
    private readonly Material _material;
    private readonly Mesh[,] _meshes = new Mesh[Enum.GetValues<TreeShape>().Length, TreeMeshes.Details];
    private readonly Dictionary<(int, int), (long Mark, Node3D Node)> _tiles = [];
    private long _shown = -1;

    public ForestView(SimWorld world, Relief relief, Material material, IEnumerable<PlantedTree> country)
    {
        (_world, _relief, _material) = (world, relief, material);
        foreach (var shape in Enum.GetValues<TreeShape>())
        {
            for (var detail = 0; detail < TreeMeshes.Details; detail++)
            {
                _meshes[(int)shape, detail] = TreeMeshes.Make(shape, detail);
            }
        }
        foreach (var tile in country.GroupBy(tree => (Mathf.FloorToInt(tree.X / (2 * Tile)), Mathf.FloorToInt(tree.Z / (2 * Tile)))))
        {
            AddChild(Plant([.. tile]));
        }
    }

    public override void _Process(double delta)
    {
        var revision = _world.Revision<Tree>();
        if (revision == _shown)
        {
            return;
        }
        _shown = revision;
        var now = PlantedTrees.OfWorld(_world).GroupBy(TileOf).ToDictionary(tile => tile.Key, tile => tile.ToList());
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
                node.AddChild(Scatter.Make(_meshes[(int)group.Key, detail], _material, copies, Ranges[detail], Ranges[detail + 1], true));
            }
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
        var height = 0.9f + (warm * 0.22f);
        return new(
            new(tree.X, _relief.HeightAt(tree.X, tree.Z) - 0.1f, tree.Z),
            tree.Turn,
            new Vector3(1, height, 1) * tree.Size,
            tint);
    }
}
