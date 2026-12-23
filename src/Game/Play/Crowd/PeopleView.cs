using Godot;
using Terra.Game.Buildings;
using Terra.Game.Land;
using Terra.Play.Time;
using Terra.Play.Words;
using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Work;

namespace Terra.Game.Play.Crowd;

/// <summary>
/// Turns the people of the rules into figures: the place between two ticks, the side to look at, and the motion.
/// A worker in a building goes to a work place of the model, because the rules only know that the person is inside.
/// </summary>
internal sealed class PeopleView(GameClock clock, LandView land, CityView city, ICrowd crowd)
{
    private const float TurnSpeed = 9;
    private const float ShiftSpeed = 3.2f;

    // Another person can be faster, so a body never slides back to a place that it left.
    private readonly Dictionary<int, Body> _bodies = [];
    private readonly List<Figure> _figures = [];

    /// <summary>The figures of the last picture, for the pointer and the marks.</summary>
    public IReadOnlyList<Figure> Figures => _figures;

    /// <summary>A blow of a tool that the player can hear.</summary>
    public event Action<Motion, Vector3>? Struck;

    public void Show(double delta)
    {
        var world = clock.Shown;
        var step = (float)delta;
        var speed = clock.IsPaused ? 0 : clock.Speed;
        _figures.Clear();
        foreach (var (person, citizen) in world.All<Citizen>())
        {
            if (!_bodies.TryGetValue(person.Id, out var body))
            {
                _bodies[person.Id] = body = new() { Direction = person.Id * 2.4f };
            }
            _figures.Add(Draw(person, citizen, body, step, speed));
        }
        crowd.Show(_figures);
        if (_bodies.Count > _figures.Count)
        {
            foreach (var gone in _bodies.Keys.Where(id => !world.Has<Citizen>(new(id))).ToList())
            {
                _bodies.Remove(gone);
            }
        }
    }

    private Figure Draw(Entity person, Citizen citizen, Body body, float step, int speed)
    {
        var world = clock.Shown;
        var now = Metres(world.Get<Position>(person));
        var before = clock.Before.TryGet<Position>(person, out var old) ? Metres(old) : now;
        var place = before.Lerp(now, clock.Blend);
        var pace = (now - before).Length() * Terra.Sim.Core.World.TicksPerSecond;
        world.TryGet<Doing>(person, out var doing);
        var deed = doing?.Act.Deed ?? Deed.Wait;
        var motion = pace > 0.05f ? Motion.Walk : MotionOf(deed);

        Vector2? face = pace > 0.05f ? now - before : null;
        var goal = Vector2.Zero;
        var high = land.HeightAt(place.X, place.Y);
        if (doing != null && motion != Motion.Walk && city.Views.TryGetValue(doing.Act.Target, out var view) && IsInside(view, now))
        {
            var spot = view.Transform * Spot(view, person, deed);
            goal = new Vector2(spot.Origin.X, spot.Origin.Z) - place;
            var look = spot.Basis.Z;
            face = new(look.X, look.Z);
            high = Mathf.Max(high, spot.Origin.Y);
        }
        else if (Under(now) is { } floor)
        {
            high = Mathf.Max(high, floor);
        }
        else if (doing is { Act.Target: > 0 } && motion != Motion.Walk && world.TryGet<Position>(new(doing.Act.Target), out var target))
        {
            face = Metres(target) - place;
        }

        body.Shift = body.Shift.MoveToward(goal, ShiftSpeed * step * Math.Max(1, speed));
        if (body.Shift != goal && motion != Motion.Walk)
        {
            // On the way to the work place, inside the building.
            (motion, face) = (Motion.Walk, goal - body.Shift);
            pace = ShiftSpeed;
        }
        place += body.Shift;
        body.High = body.High is { } last ? Mathf.MoveToward(last, high, 4 * step * Math.Max(1, speed)) : high;
        if (face is { } way && way.LengthSquared() > 0.0001f)
        {
            body.Direction = Mathf.LerpAngle(body.Direction, Mathf.Atan2(way.X, way.Y), 1 - Mathf.Exp(-TurnSpeed * step * Math.Max(1, speed)));
        }
        Advance(person, body, motion, motion == Motion.Walk ? pace : 1, step * speed, new(place.X, body.High.Value, place.Y));

        var hands = world.Get<Hands>(person);
        var isChild = !Terra.Sim.Citizens.Body.IsAdult(citizen, world.Now);
        var age = Terra.Sim.Citizens.Body.Age(citizen, world.Now);
        var tall = isChild ? 0.55f + (age * 0.027f) : 0.94f + (SoftNoise.Hash(person.Id, 1, 350) * 0.12f);
        return new(
            person.Id, new(place.X, body.High.Value, place.Y), body.Direction,
            new(citizen.Sex == Sex.Female, isChild, person.Id, tall),
            motion, body.Progress, pace, ToolOf(person, hands, motion), hands.Load, hands.Amount);
    }

    private void Advance(Entity person, Body body, Motion motion, float pace, float step, Vector3 place)
    {
        if (motion != body.Motion)
        {
            (body.Motion, body.Progress) = (motion, motion == Motion.Walk ? 0 : SoftNoise.Hash(person.Id, 2, 350) * 0.4f);
        }
        var before = body.Progress;
        body.Progress += pace * step;
        if (Swing.Seconds(motion) is var beat and > 0 && Mathf.Floor((before / beat) - Swing.Hit) != Mathf.Floor((body.Progress / beat) - Swing.Hit))
        {
            Struck?.Invoke(motion, place);
        }
    }

    // The height of the floor, for a person who walks through a building.
    private float? Under(Vector2 at)
    {
        foreach (var view in city.Views.Values)
        {
            if (IsInside(view, at))
            {
                return view.Position.Y + 0.12f;
            }
        }
        return null;
    }

    private static bool IsInside(BuildingView view, Vector2 at) =>
        view.Building.Covers(new((int)(at.X / 2), (int)(at.Y / 2)));

    // Each worker of a workshop has an own place. Builders stand around the walls.
    private Transform3D Spot(BuildingView view, Entity person, Deed deed)
    {
        if (deed is Deed.Build or Deed.Demolish)
        {
            return Around(view.Model.Ground, SoftNoise.Hash(person.Id, view.Building.Column, 351));
        }
        if (deed is Deed.Take or Deed.Put or Deed.Wait)
        {
            return view.Model.Marker("Store");
        }
        var number = 0;
        foreach (var (other, job) in clock.Shown.All<Job>())
        {
            if (other == person)
            {
                break;
            }
            number += clock.Shown.TryGet<Job>(person, out var own) && own.Workplace == job.Workplace ? 1 : 0;
        }
        return view.Model.Work(number);
    }

    private static Transform3D Around(Rect2 ground, float share)
    {
        var inner = ground.Grow(-0.45f);
        var along = share * 2 * (inner.Size.X + inner.Size.Y);
        var (x, z, way) = along switch
        {
            _ when along < inner.Size.X => (inner.Position.X + along, inner.End.Y, Vector3.Forward),
            _ when along < inner.Size.X + inner.Size.Y => (inner.End.X, inner.End.Y - (along - inner.Size.X), Vector3.Left),
            _ when along < (2 * inner.Size.X) + inner.Size.Y => (inner.End.X - (along - inner.Size.X - inner.Size.Y), inner.Position.Y, Vector3.Back),
            _ => (inner.Position.X, inner.Position.Y + (along - (2 * inner.Size.X) - inner.Size.Y), Vector3.Right),
        };
        return new(new Basis(Vector3.Up, Mathf.Atan2(way.X, way.Z)), new(x, 0.03f, z));
    }

    private HeldTool ToolOf(Entity person, Hands hands, Motion motion)
    {
        if (motion == Motion.Hammer)
        {
            return HeldTool.Hammer;
        }
        if (!hands.HasTool)
        {
            return motion == Motion.Chop ? HeldTool.Axe : motion == Motion.Dig ? HeldTool.Pick : HeldTool.None;
        }
        return PersonWords.ToolOf(clock.Shown, person.Id) switch
        {
            BuildingType.Quarry => HeldTool.Pick,
            BuildingType.Farm => HeldTool.Sickle,
            _ => HeldTool.Axe,
        };
    }

    private static Motion MotionOf(Deed deed) => deed switch
    {
        Deed.Chop => Motion.Chop,
        Deed.Build or Deed.Demolish => Motion.Hammer,
        Deed.Sow => Motion.Sow,
        Deed.Harvest => Motion.Reap,
        Deed.Dig => Motion.Dig,
        Deed.Grind => Motion.Grind,
        Deed.Bake => Motion.Bake,
        Deed.DrawWater => Motion.DrawWater,
        Deed.Take or Deed.Put => Motion.Lift,
        _ => Motion.Stand,
    };

    private static Vector2 Metres(Position at) => new(at.X / 1000f, at.Z / 1000f);

    // What the picture remembers of a person from one frame to the next one.
    private sealed class Body
    {
        public Vector2 Shift { get; set; }

        public float? High { get; set; }

        public float Direction { get; set; }

        public Motion Motion { get; set; }

        public float Progress { get; set; }
    }
}

/// <summary>The rhythm of a work, for the arm and for the sound.</summary>
internal static class Swing
{
    /// <summary>The part of the beat when the tool hits.</summary>
    public const float Hit = 0.62f;

    /// <summary>The seconds of one blow, or 0 for a motion with no blow.</summary>
    public static float Seconds(Motion motion) => motion switch
    {
        Motion.Chop => 1.25f,
        Motion.Dig => 1.4f,
        Motion.Hammer => 0.75f,
        _ => 0,
    };
}
