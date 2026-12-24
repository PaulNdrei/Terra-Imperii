using Godot;
using Terra.Game.Buildings;
using Terra.Game.Farms;
using Terra.Game.Land;
using Terra.Play.Build;
using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Orders;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Play;

/// <summary>
/// The see-through building at the pointer, and the ground that it takes. The rules say if it fits, and this class only
/// shows the answer. It also shows the orders that wait during a pause.
/// </summary>
internal sealed partial class Placer(PlayState play, LandView land, Paints paints) : Node3D
{
    private readonly Dictionary<Draft, Node3D> _waiting = [];
    private readonly ForeignLand _foreign = new();
    private readonly Ways _ways = new();
    private Node3D? _shown;
    private Vector2? _start;
    private Vector2 _at;
    private (Design, Cell, int, Cell?, long)? _seen;

    /// <summary>What the pointer holds, or null.</summary>
    public Draft? Draft { get; private set; }

    /// <summary>The city whose land the building would take, or null.</summary>
    public int? Host { get; private set; }

    public int Turn { get; set; }

    public bool IsDragging => _start is not null;

    public static bool HasDrag(BuildingType type) => type is BuildingType.Farm or BuildingType.Road || BuildingKinds.Of(type, Civilization.Rome).Deck is not null;

    public void Rotate(int step) => Turn = Mathf.PosMod(Turn + step, 4);

    /// <summary>The start of a drag, for a field or a road.</summary>
    public void Begin(Vector2 place) => _start = place;

    public void End() => _start = null;

    public void MoveTo(Vector2 place) => _at = place;

    public override void _Process(double delta)
    {
        ShowWaiting();
        if (play.Mode != Mode.Placing)
        {
            (Draft, _seen, _start) = (null, null, null);
            _shown?.QueueFree();
            _shown = null;
            return;
        }
        var world = play.World;
        var cell = Cell.Of(Millimetres(_at));
        var start = _start is { } from ? Cell.Of(Millimetres(from)) : (Cell?)null;

        // The check reads every tree, so it runs only after a move or a change of the world.
        var waiting = play.Clock.Waiting;
        var changes = waiting.Count + world.Revision<Building>() + world.Revision<Sim.Terrain.Tree>() + world.Revision<Sim.Goods.Pile>() + world.Revision<PendingOrder>();
        var now = (play.Held, cell, Turn, start, changes);
        if (now == _seen)
        {
            return;
        }
        _seen = now;
        Draft = (play.Type, _start) switch
        {
            (BuildingType.Road, { } first) => Draft.Road(world, Cell.Of(Millimetres(first)), cell),
            (BuildingType.Farm, { } first) when start != cell => Draft.Farm(world, Millimetres(first), Millimetres(_at)),
            _ when Culture.PeopleOf(world).Of(play.Type).Deck is not null => Draft.Bridge(world, play.Type, start ?? cell, start is null ? null : cell, _ways),
            (BuildingType.Quarry, _) => play.Stone.Snap(Millimetres(_at), Turn),
            _ => Draft.At(world, play.Held, Millimetres(_at), Turn),
        };
        Draft = Draft.Among(Waiting.Drafts(play.World, waiting));
        _shown?.QueueFree();
        Host = _foreign.Host(world, Draft);
        _shown = Picture(Draft, !Draft.Fits ? Marks.Refused : Host is null ? Marks.Fits : Marks.Risky);
        AddChild(_shown);
    }

    /// <summary>The middle of what the pointer holds.</summary>
    public Vector2 Middle => Draft is { } draft && draft.Building.Type != BuildingType.Road ? new(draft.Building.Middle.X / 1000f, draft.Building.Middle.Z / 1000f) : _at;

    private static Position Millimetres(Vector2 place) => new((int)(Mathf.Max(0, place.X) * 1000), (int)(Mathf.Max(0, place.Y) * 1000));

    private void ShowWaiting()
    {
        if (!play.Clock.IsPaused && !play.Clock.IsShared && _waiting.Count == 0)
        {
            return;
        }
        var drafts = Waiting.Drafts(play.World, play.Clock.Waiting);
        foreach (var gone in _waiting.Keys.Where(draft => !drafts.Any(other => other.Order == draft.Order)).ToList())
        {
            _waiting[gone].QueueFree();
            _waiting.Remove(gone);
        }
        foreach (var draft in drafts.Where(draft => !_waiting.Keys.Any(other => other.Order == draft.Order)))
        {
            AddChild(_waiting[draft] = Picture(draft, new Color("ffd36b")));
        }
    }

    private Node3D Picture(Draft draft, Color answer)
    {
        var node = new Node3D();
        void Area(IEnumerable<Cell> cells, Color color, float spread)
        {
            var paint = new ShaderMaterial { Shader = GD.Load<Shader>("res://Play/area.gdshader") };
            paint.SetShaderParameter("tint", color);
            node.AddChild(new MeshInstance3D { Mesh = Patch.Over(land, [.. cells], 3, spread, 0.16f), MaterialOverride = paint });
        }
        if (draft.Building.Type == BuildingType.Road)
        {
            var bad = draft.Bad.ToHashSet();
            Area(draft.Cells.Where(cell => !bad.Contains(cell)), answer, 1.18f);
            Area(bad, Marks.Refused, 1.05f);
            return node;
        }
        if (draft.Building.Kind.Deck is not null)
        {
            // The colored ground is where the bridge stands on the banks.
            Area(draft.Building.Cells().Where(over => !Crossings.IsOver(draft.Building, over)), answer, 1.25f);
            var bridge = new BridgeView(land, paints, draft.Building);
            bridge.BecomeGhost(answer);
            node.AddChild(bridge);
            return node;
        }
        Area(draft.Building.Cells().Append(draft.Building.Entrance), answer, 1.12f);
        if (draft.Cells.Count > 0)
        {
            Area(draft.Cells, draft.Fits ? new Color("e9c65a") : answer, 1.32f);
        }
        var view = new BuildingView(land, paints, draft.Building);
        view.BecomeGhost(answer);
        node.AddChild(view);
        return node;
    }
}
