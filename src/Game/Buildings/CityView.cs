using Godot;
using Terra.Game.Audio;
using Terra.Game.Land;
using Terra.Game.Moments;
using Terra.Play.Cities;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Homes;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Buildings;

/// <summary>Draws every building of the world except the roads, and opens the roofs near the camera.</summary>
internal sealed partial class CityView(SimWorld world, LandView land, Paints paints) : Node3D
{
    // The roof goes away when the eye is this near. It comes back a little later, so that it never blinks.
    private const float OpenFrom = 27;
    private const float CloseFrom = 32;

    private readonly Dictionary<int, BuildingView> _views = [];
    private readonly Dictionary<int, BridgeView> _bridges = [];
    private (long, long, long) _seen = (-1, -1, -1);
    private bool _isFirst = true;

    /// <summary>A building needs its ground free of flowers and grass. The land can listen to it.</summary>
    public event Action<Vector2[]>? Covered;

    public IReadOnlyDictionary<int, BuildingView> Views => _views;

    public IReadOnlyDictionary<int, BridgeView> Bridges => _bridges;

    /// <summary>The things below the pointer and in the selection, which get light and an open roof.</summary>
    public int Hovered { get; set; }

    public Func<int, bool> IsSelected { get; set; } = _ => false;

    /// <summary>
    /// While the player is one of the people, only this building opens, or none with 0. With null, the camera and the
    /// selection open them.
    /// </summary>
    public int? OnlyOpen { get; set; }

    /// <summary>The speed of the game, or 0 in a pause.</summary>
    public int Speed { get; set; } = 1;

    /// <summary>Reads the world again after a tick.</summary>
    public void Follow()
    {
        var now = (world.Revision<Building>(), world.Revision<Site>() + world.Revision<Demolition>(), world.Revision<WorkDone>());
        if (now == _seen)
        {
            return;
        }
        _seen = now;
        foreach (var gone in _views.Keys.Where(id => !world.Has<Building>(new(id))).ToList())
        {
            if (_views[gone].IsDown)
            {
                Sounds.PlayAt(Sound.FallingWall, _views[gone].Position);
            }
            _views[gone].Leave();
            _views.Remove(gone);
        }
        foreach (var gone in _bridges.Keys.Where(id => !world.Has<Building>(new(id))).ToList())
        {
            _bridges[gone].Leave();
            _bridges.Remove(gone);
        }
        foreach (var (entity, building) in world.All<Building>())
        {
            if (building.Kind.Deck != null)
            {
                Follow(entity, building);
                continue;
            }
            if (building.Kind.Open)
            {
                continue;
            }
            if (!_views.TryGetValue(entity.Id, out var view))
            {
                _views[entity.Id] = view = new(land, paints, building, world.IsForeign(entity.Id), !_isFirst);
                AddChild(view);
                Covered?.Invoke(Outline(view));
                if (!_isFirst && !world.IsForeign(entity.Id))
                {
                    Moments.Moments.Show(Moment.BuildingPlaced, view.Position);
                }
            }
            var (wasReady, stood) = (view.IsReady, view.Stage);
            var isDown = world.Has<Demolition>(entity);
            view.Show(isDown ? 1000 - Demolishing.Progress(world, entity) : Construction.Progress(world, entity), isDown);
            if (isDown && view.Stage < stood)
            {
                Sounds.PlayAt(Sound.FallingWall, view.Position);
            }
            if (view.IsReady && !wasReady && !isDown && !_isFirst && !world.IsForeign(entity.Id))
            {
                Moments.Moments.Show(Moment.BuildingReady, view.Position);
            }
        }
        _isFirst = false;
    }

    private void Follow(Entity entity, Building bridge)
    {
        var place = new Vector3(bridge.Entrance.Center.X / 1000f, 0, bridge.Entrance.Center.Z / 1000f);
        place.Y = land.HeightAt(place.X, place.Z);
        if (!_bridges.TryGetValue(entity.Id, out var view))
        {
            _bridges[entity.Id] = view = new(land, paints, bridge);
            AddChild(view);
            Covered?.Invoke(view.Outline(1.4f, 2.4f));
            if (world.Has<Site>(entity))
            {
                Covered?.Invoke(view.StoreGround);
            }
            if (!_isFirst)
            {
                Moments.Moments.Show(Moment.BuildingPlaced, place);
            }
        }
        var (wasReady, isDown) = (view.IsReady, world.Has<Demolition>(entity));
        view.Show(isDown ? 1000 - Demolishing.Progress(world, entity) : Construction.Progress(world, entity), isDown);
        if (view.IsReady && !wasReady && !isDown && !_isFirst)
        {
            Moments.Moments.Show(Moment.BuildingReady, view.Position + (Vector3.Up * 5));
        }
    }

    public override void _Process(double delta)
    {
        foreach (var (id, bridge) in _bridges)
        {
            (bridge.IsHovered, bridge.Speed) = (id == Hovered || IsSelected(id), Speed);
        }
        var eye = GetViewport().GetCamera3D()?.GlobalPosition ?? Vector3.Zero;
        foreach (var (id, view) in _views)
        {
            var apart = eye.DistanceTo(view.Position + (Vector3.Up * 2));
            view.IsOpen = OnlyOpen is { } only ? id == only : IsSelected(id) || apart < (view.IsOpen ? CloseFrom : OpenFrom);
            view.IsHovered = id == Hovered;
            view.Speed = Speed;
            view.IsLit = Hearth.IsLit(world, new(id));
        }
    }

    private static Vector2[] Outline(BuildingView view)
    {
        var ground = view.Model.Ground;
        return
        [
            .. ((Vector2[])[ground.Position, new(ground.End.X, ground.Position.Y), ground.End, new(ground.Position.X, ground.End.Y)])
                .Select(corner => view.Transform * new Vector3(corner.X, 0, corner.Y)).Select(place => new Vector2(place.X, place.Z)),
        ];
    }
}
