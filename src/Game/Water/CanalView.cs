using Godot;
using Terra.Game.Buildings;
using Terra.Game.Farms;
using Terra.Game.Land;
using Terra.Game.World;
using Terra.Play.Maps;
using Terra.Play.Water;
using Terra.Sim.Buildings;
using Terra.Sim.Terrain;
using Terra.Sim.Water;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Water;

/// <summary>
/// Draws the canals: a strip of earth while people dig, then a ditch with banks, the water in it, and a bridge below each
/// road that crosses it.
/// </summary>
internal sealed partial class CanalView : Node3D
{
    private const int Tile = 24;

    private readonly SimWorld _world;
    private readonly LandView _land;
    private readonly Paints _paints;
    private readonly ShaderMaterial _bank;
    private readonly ShaderMaterial _water;
    private readonly Dictionary<(int, int), (int Mark, Node3D Node)> _tiles = [];
    private readonly Dictionary<(Cell, bool), MeshInstance3D> _bridges = [];
    private readonly HashSet<Cell> _covered = [];
    private MeshInstance3D? _sites;
    private HashSet<Cell> _dug = [];

    // The ready canals, with the cells of the river where they open.
    private HashSet<Cell> _opened = [];
    private (long, long, long) _seen;

    public CanalView(SimWorld world, LandView land, Paints paints)
    {
        (_world, _land, _paints) = (world, land, paints);
        (_bank, _water) = (land.Paint("res://Water/bank.gdshader"), land.Paint("res://Water/canal_water.gdshader"));
        WaterView.Paint(_water, WaterLook.Of(NewGame.MapOf(land.Ground)));
        AddChild(new WarmUp(new MeshInstance3D { Mesh = new PlaneMesh(), MaterialOverride = _bank }, new MeshInstance3D { Mesh = new PlaneMesh(), MaterialOverride = _water }));
    }

    public event Action<Vector2[]>? Covered;

    public void Follow()
    {
        var now = (_world.Revision<Building>(), _world.Revision<Site>(), _world.Revision<Channel>());
        if (now == _seen)
        {
            return;
        }
        _seen = now;
        var ready = _world.All<Channel>().ToDictionary(item => _world.Get<Building>(item.Entity).Entrance, item => item.Component);
        var sites = _world.All<Site>().Select(item => _world.Get<Building>(item.Entity)).Where(building => building.Type == BuildingType.Canal)
            .Select(building => building.Entrance).ToHashSet();
        if (ready.Count > 0 || _tiles.Count > 0)
        {
            Dig(ready);
        }
        Mark(sites);
        // The leaves of a plant beside the ditch would hide the water, so the banks are free too.
        const float free = 0.7f;
        foreach (var cell in _opened.Concat(sites).Where(_covered.Add))
        {
            var (x, z) = (cell.C * 2f, cell.R * 2f);
            Covered?.Invoke([new(x - free, z - free), new(x + 2 + free, z - free), new(x + 2 + free, z + 2 + free), new(x - free, z + 2 + free)]);
        }
        _covered.RemoveWhere(cell => !_opened.Contains(cell) && !sites.Contains(cell));
    }

    private void Dig(Dictionary<Cell, Channel> ready)
    {
        var shape = new ChannelShape(_land.Ground, ready);
        _opened = [.. shape.Cells.Select(item => item.Cell)];
        var roads = _world.All<Building>().Where(item => item.Component.Type == BuildingType.Road && !_world.Has<Site>(item.Entity))
            .Select(item => item.Component.Entrance).ToHashSet();
        var bridges = ready.Keys.Where(roads.Contains).ToHashSet();
        _land.Dig(shape, bridges);
        Cross(bridges, roads, shape);

        // A cell beside the ditch belongs to one square only, so no bank is there two times.
        var tiles = shape.Cells.SelectMany(item => Patch.Around(item.Cell)).Distinct()
            .GroupBy(cell => (Mathf.FloorToInt(cell.C / (float)Tile), Mathf.FloorToInt(cell.R / (float)Tile))).ToDictionary(tile => tile.Key, tile => tile.ToList());
        foreach (var key in _tiles.Keys.Union(tiles.Keys).ToList())
        {
            var cells = tiles.GetValueOrDefault(key, []);
            var mark = cells.SelectMany(Patch.Around).Distinct().Where(shape.Has)
                .Aggregate(cells.Count, (all, cell) => HashCode.Combine(all, cell, shape.WaysOf(cell), shape.FlowOf(cell), shape.LevelOf(cell), ready.GetValueOrDefault(cell)));
            mark = cells.Where(roads.Contains).Aggregate(mark, HashCode.Combine);
            if (_tiles.TryGetValue(key, out var old))
            {
                if (old.Mark == mark)
                {
                    continue;
                }
                old.Node.QueueFree();
                _tiles.Remove(key);
            }
            if (cells.Count > 0)
            {
                var node = new Node3D();
                var (banks, water) = CanalMesh.Make(shape, cells, _land.HeightAt, roads);
                node.AddChild(new MeshInstance3D { Mesh = banks, MaterialOverride = _bank, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
                node.AddChild(new MeshInstance3D { Mesh = water, MaterialOverride = _water, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
                AddChild(node);
                _tiles[key] = (mark, node);
            }
        }
    }

    // The road goes to its neighbors. Without one, it goes straight over the ditch.
    private void Cross(HashSet<Cell> bridges, HashSet<Cell> roads, ChannelShape shape)
    {
        var wanted = bridges.ToDictionary(cell => (cell, IsAlongX(cell)));
        foreach (var gone in _bridges.Keys.Where(key => !wanted.ContainsKey(key)).ToList())
        {
            _bridges[gone].QueueFree();
            _bridges.Remove(gone);
        }
        foreach (var key in wanted.Keys.Where(key => !_bridges.ContainsKey(key)))
        {
            var (cell, isAlongX) = key;
            var mesh = Bridge.Make(_land.HeightAt, new((cell.C * 2) + 1, (cell.R * 2) + 1), isAlongX ? Vector2.Right : Vector2.Down);
            AddChild(_bridges[key] = new MeshInstance3D { Mesh = mesh, MaterialOverride = _paints.Solid });
        }

        bool IsAlongX(Cell cell)
        {
            var ways = shape.WaysOf(cell);
            var isDitchAlongX = ways.HasFlag(Ways.East) || ways.HasFlag(Ways.West);
            var isDitchAlongZ = ways.HasFlag(Ways.North) || ways.HasFlag(Ways.South);
            return isDitchAlongX == isDitchAlongZ
                ? roads.Contains(cell with { C = cell.C + 1 }) || roads.Contains(cell with { C = cell.C - 1 })
                : isDitchAlongZ;
        }
    }

    private void Mark(HashSet<Cell> sites)
    {
        if (sites.SetEquals(_dug))
        {
            return;
        }
        _dug = sites;
        _sites?.QueueFree();
        _sites = null;
        if (sites.Count > 0)
        {
            AddChild(_sites = new MeshInstance3D
            {
                Mesh = Patch.Over(_land, sites, 4, 1.02f, 0.05f),
                MaterialOverride = _paints.Yard,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            });
        }
    }
}
