using Godot;
using Terra.Game.Buildings;
using Terra.Game.Land;
using Terra.Play.Herding;
using Terra.Play.Time;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Herding;
using Flat = System.Numerics.Vector2;
using Plan = System.Numerics.Matrix3x2;

namespace Terra.Game.Life;

/// <summary>Draws the sheep of each sheepfold. The rules give the middle of a flock, and `Herd` the place of each sheep.</summary>
internal sealed partial class FlockView(GameClock clock, LandView land, CityView city) : Node3D
{
    private const float Pace = 7;
    private const float HeadDown = 1;
    private const float HeadSpeed = 1.4f;

    private readonly UsedGround _ground = new();
    private readonly Dictionary<int, Group> _groups = [];

    public override void _Process(double delta)
    {
        var world = clock.Shown;
        foreach (var gone in _groups.Keys.Where(id => !world.Has<Flock>(new(id))).ToList())
        {
            _groups[gone].Shapes.QueueFree();
            _groups.Remove(gone);
        }
        var step = clock.IsPaused ? 0 : (float)delta * clock.Speed;
        foreach (var (fold, flock) in world.All<Flock>())
        {
            if (city.Views.GetValueOrDefault(fold.Id) is { } view)
            {
                Show(fold, flock, view, step);
            }
        }
    }

    private void Show(Entity fold, Flock flock, BuildingView view, float step)
    {
        _ground.Follow(clock.Shown);
        if (!_groups.TryGetValue(fold.Id, out var group))
        {
            var shapes = new Creatures(land, CreatureMeshes.Sheep(), flock.Count, true, new(0, 0.53f, -0.34f), true);
            AddChild(shapes);
            _groups[fold.Id] = group = new(shapes, new Herd(flock.Count, fold.Id), PenOf(view), view.Position.Y, [.. Enumerable.Range(0, flock.Count).Select(i => new Look { Beat = i * 1.7f })]);
        }
        var now = Metres(flock.At);
        var before = clock.Before.TryGet<Flock>(fold, out var old) ? Metres(old.At) : now;
        group.Herd.Move(Flat.Lerp(before, now, clock.Blend), group.Pen, _ground, step);

        var bare = Mathf.Clamp(1 - (flock.Fleece * 2f / Flocks.FullFleece), 0, 1);
        var shorn = flock.Fleece > 0 && Clock.SeasonOf(clock.Shown.Now) == Season.Spring ? flock.Count - Flocks.ToShear(flock, clock.Shown.Now) : 0;
        for (var i = 0; i < flock.Count; i++)
        {
            Draw(group, i, i < shorn && shorn < flock.Count ? 1 : bare, step);
        }
    }

    private void Draw(Group group, int number, float bare, float step)
    {
        var (sheep, look) = (group.Herd.Sheep[number], group.Looks[number]);
        look.Beat += step * Pace * (0.12f + sheep.Speed);
        look.Down = Mathf.MoveToward(look.Down, sheep.Eats && sheep.Speed < 0.3f ? HeadDown : 0, step * HeadSpeed);

        // Wool goes in one cut and comes back slowly, but never in one picture.
        look.Bare = look.Bare < 0 ? bare : Mathf.MoveToward(look.Bare, bare, step);
        var place = new Vector3(sheep.At.X, land.HeightAt(sheep.At.X, sheep.At.Y), sheep.At.Y);
        var way = new Vector3(sheep.Ahead.X, 0, sheep.Ahead.Y);
        way.Y = (land.HeightAt(place.X + way.X, place.Z + way.Z) - place.Y) * 0.8f;
        place.Y = group.Pen.Covers(sheep.At) ? Mathf.Max(place.Y, group.Floor) : place.Y;
        var chew = look.Down * 0.05f * Mathf.Sin((look.Beat * 2) + number);
        var share = Mathf.Clamp(sheep.Speed / 1.6f, 0, 1.15f);
        group.Shapes.Set(number, place, way, 1.02f + (0.13f * Mathf.Sin(number * 2.3f)), new(look.Beat, share, look.Down + chew - 0.02f, look.Bare));
    }

    // From the plan of the art script, where y goes to the back, to the land.
    private static Pen PenOf(BuildingView view)
    {
        var fit = view.Transform * view.Model.Fit;
        var (x, y) = (fit.Basis.X, -fit.Basis.Z);
        return new(new Plan(x.X, x.Z, y.X, y.Z, fit.Origin.X, fit.Origin.Z), new(view.Position.X, view.Position.Z), view.Model.Ground.Size.X, view.Model.Ground.Size.Y);
    }

    private static Flat Metres(Position at) => new(at.X / 1000f, at.Z / 1000f);

    private sealed record Group(Creatures Shapes, Herd Herd, Pen Pen, float Floor, Look[] Looks);

    private sealed class Look
    {
        public float Beat { get; set; }

        public float Down { get; set; }

        public float Bare { get; set; } = -1;
    }
}
