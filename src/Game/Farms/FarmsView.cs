using Godot;
using Terra.Game.Buildings;
using Terra.Game.Land;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Farming;
using Terra.Sim.Sight;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Farms;

/// <summary>Draws the fields: the soil with its rows, and the plants that grow on it.</summary>
internal sealed partial class FarmsView(SimWorld world, LandView land, Paints paints) : Node3D
{
    private const double SecondsBetweenLooks = 0.5;

    private readonly Dictionary<int, FieldView> _fields = [];
    private readonly ShaderMaterial _plants = paints.Make("res://Farms/crop.gdshader");
    private readonly ArrayMesh _tuft = Tuft();
    private long _seen = -1;
    private long _seenPlots = -1;
    private double _sinceLook;

    public event Action<Vector2[]>? Covered;

    public void Follow()
    {
        if (world.Revision<Field>() == _seen)
        {
            return;
        }
        var isFirst = _seen < 0;
        _seen = world.Revision<Field>();
        foreach (var gone in _fields.Keys.Where(id => !world.Has<Field>(new(id))).ToList())
        {
            _fields[gone].Leave();
            _fields.Remove(gone);
        }
        foreach (var (farm, field) in world.All<Field>())
        {
            if (_fields.ContainsKey(farm.Id))
            {
                continue;
            }
            var view = new FieldView(land, paints.Make("res://Farms/soil.gdshader"), _plants, _tuft, field, !isFirst);
            _fields[farm.Id] = view;
            AddChild(view);
            view.Grow(world, field, TimeOf(farm));
            foreach (var cell in Patch.Covered(field.Cells, FieldView.Spread))
            {
                Covered?.Invoke(GroundCover.Outline(cell));
            }
        }
    }

    public override void _Process(double delta)
    {
        // Plants grow slowly. A new seed or a cut plant shows at once.
        _sinceLook += delta;
        if (_sinceLook < SecondsBetweenLooks && world.Revision<Plot>() == _seenPlots)
        {
            return;
        }
        (_sinceLook, _seenPlots) = (0, world.Revision<Plot>());
        foreach (var (id, view) in _fields)
        {
            if (world.TryGet<Field>(new Entity(id), out var field))
            {
                view.Grow(world, field, TimeOf(new(id)));
            }
        }
    }

    // The plants of others do not grow while nobody looks, because we remember them as they were.
    private long TimeOf(Entity farm) => Ownership.Of(world, farm) != Ownership.FirstCity && world.TryGet<Position>(farm, out var place)
        ? Sights.LastLook(world, Ownership.FirstCity, place) ?? world.Now : world.Now;

    // Some stalks with an ear. The alpha of the color marks the ear.
    private static ArrayMesh Tuft()
    {
        var sculpt = new Sculpt();
        for (var i = 0; i < 7; i++)
        {
            var turn = i * 2.4f;
            var way = new Vector3(Mathf.Cos(turn), 0, Mathf.Sin(turn));
            var foot = way * (0.03f + (0.17f * Mathf.Sqrt(i / 7f)));
            var tall = 0.92f + (SoftNoise.Hash(i, 1, 300) * 0.22f);
            var side = new Vector3(-way.Z, 0, way.X) * 0.024f;
            var top = (foot * 1.35f) + new Vector3(0, tall * 0.74f, 0);
            var normal = Vector3.Up + (way * 0.6f);
            var stalk = new Color(1, 1, 1, 0);
            var (a, b) = (sculpt.Add(foot - side, normal, stalk), sculpt.Add(foot + side, normal, stalk));
            var (c, d) = (sculpt.Add(top - (side * 0.7f), normal, stalk), sculpt.Add(top + (side * 0.7f), normal, stalk));
            sculpt.Face(a, b, c);
            sculpt.Face(b, d, c);
            var ear = new Color(1, 1, 1, 1);
            var tip = (foot * 1.5f) + new Vector3(0, tall, 0);
            var middle = top.Lerp(tip, 0.4f);
            var (e, f) = (sculpt.Add(middle - (side * 2.1f), normal, ear), sculpt.Add(middle + (side * 2.1f), normal, ear));
            var (g, h) = (sculpt.Add(top, normal, ear), sculpt.Add(tip, normal, ear));
            sculpt.Face(g, e, h);
            sculpt.Face(g, h, f);
        }
        return sculpt.Build();
    }
}
