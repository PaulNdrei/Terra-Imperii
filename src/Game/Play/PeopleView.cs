using Godot;
using Terra.Game.Buildings;
using Terra.Game.Land;
using Terra.Game.People;
using Terra.Play.Time;
using Terra.Play.Words;
using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Work;

namespace Terra.Game.Play;

/// <summary>
/// Turns the people of the rules into the people of the picture: the place between two ticks, the side to look at, and the motion.
/// A worker in a building goes to a work place of the model, because the rules only know that the person is inside.
/// </summary>
internal sealed class PeopleView(GameClock clock, LandView land, CityView city, Crowd crowd)
{
    private const float TurnSpeed = 9;
    private const float ShiftSpeed = 3.2f;

    // Another person can be faster, so a body never slides back to a place that it left.
    private readonly Dictionary<int, Body> _bodies = [];
    private readonly List<PersonView> _figures = [];
    private readonly Dictionary<int, (int Bed, int Seat)> _atHome = [];
    private long _sharedAt = -1;

    /// <summary>The figures of the last picture, for the pointer and the marks.</summary>
    public IReadOnlyList<PersonView> Figures => _figures;

    /// <summary>The body that the player leads, or null. It is where the player wants it, not where the rules are.</summary>
    public LedBody? Led { get; set; }

    /// <summary>The camera is with one of the people, or on the way.</summary>
    public bool IsNear { get; set; }

    /// <summary>A blow of a tool that the player can hear.</summary>
    public event Action<Blow, Vector3>? Struck;

    /// <summary>
    /// A person did some work since the last picture. The numbers are the seconds of the motion before and now. The sounds
    /// follow it.
    /// </summary>
    public event Action<Entity, Move, double, double, Vector3>? Worked;

    public void Show(double delta)
    {
        var world = clock.Shown;
        var step = (float)delta;
        var speed = clock.IsPaused ? 0 : clock.Speed;
        _figures.Clear();
        ShareHomes();
        foreach (var (person, citizen) in world.All<Citizen>())
        {
            if (!_bodies.TryGetValue(person.Id, out var body))
            {
                _bodies[person.Id] = body = new() { Direction = person.Id * 2.4f };
            }
            _figures.Add(Draw(person, citizen, body, step, speed));
        }
        // The clock already moves the people smoothly between two ticks, also when a tick is slow. So the crowd gets the
        // place of this picture, and a "tick" of the crowd is one picture.
        crowd.Speed = speed;
        crowd.TickSeconds = Mathf.Max(0.0001f, step * speed);
        crowd.AtEyes = Led is { IsAtEyes: true } led ? led.Person : 0;
        crowd.IsNear = IsNear;
        crowd.Show(_figures);
        if (_bodies.Count > _figures.Count)
        {
            foreach (var gone in _bodies.Keys.Where(id => !world.Has<Citizen>(new(id))).ToList())
            {
                _bodies.Remove(gone);
            }
        }
    }

    /// <summary>Where the rules have a person at this picture, in metres.</summary>
    public Vector2 PlaceOf(Entity person)
    {
        var now = Metres(clock.Shown.Get<Position>(person));
        return clock.Before.TryGet<Position>(person, out var old) ? Metres(old).Lerp(now, clock.Blend) : now;
    }

    private PersonView Draw(Entity person, Citizen citizen, Body body, float step, int speed)
    {
        var world = clock.Shown;
        var now = Metres(world.Get<Position>(person));
        var before = clock.Before.TryGet<Position>(person, out var old) ? Metres(old) : now;
        var place = before.Lerp(now, clock.Blend);
        var pace = (now - before).Length() * Terra.Sim.Core.World.TicksPerSecond;
        world.TryGet<Doing>(person, out var doing);
        var led = Led is { } mine && mine.Person == person.Id ? mine : (LedBody?)null;
        if (led is { } own)
        {
            // The way of this picture, in the same form as the way between two ticks.
            (now, before, place, pace) = (own.Place, own.Place - own.Speed, own.Place, own.Speed.Length());
        }
        var deed = doing?.Act.Deed ?? Deed.Wait;
        var home = pace > 0.05f || deed is not (Deed.Eat or Deed.Sleep or Deed.Wait) ? null : HomeAround(person, deed, now);
        var seat = home is null || deed == Deed.Sleep ? null : HomePlaces.Seat(home.Model, home.Building.Type, _atHome[person.Id].Seat);
        var motion = pace > 0.05f ? Move.Walk : seat is null ? MotionOf(deed) : deed == Deed.Eat ? Move.Eat : Move.Sit;

        Vector2? face = pace > 0.05f ? now - before : null;
        var goal = Vector2.Zero;
        var high = land.HeightAt(place.X, place.Y);
        if (home is not null)
        {
            var spot = home.Transform * (deed == Deed.Sleep
                ? HomePlaces.Bed(home.Model, home.Building.Type, _atHome[person.Id].Bed)
                : seat ?? home.Model.Work(0));
            goal = new Vector2(spot.Origin.X, spot.Origin.Z) - place;
            face = new(spot.Basis.Z.X, spot.Basis.Z.Z);
            high = Mathf.Max(high, spot.Origin.Y);
        }
        else if (doing != null && motion != Move.Walk && PlaceOf(doing.Act, now) is { } view)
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
        else if (doing is { Act.Target: > 0 } && motion != Move.Walk && world.TryGet<Position>(new(doing.Act.Target), out var target))
        {
            face = Metres(target) - place;
        }

        if (led is { Direction: { } side } && (motion == Move.Walk || face is null))
        {
            face = new(Mathf.Sin(side), Mathf.Cos(side));
        }

        body.Shift = body.Shift.MoveToward(goal, ShiftSpeed * step * Math.Max(1, speed));
        if (body.Shift != goal && motion != Move.Walk)
        {
            // On the way to the work place, inside the building.
            (motion, face) = (Move.Walk, goal - body.Shift);
            pace = ShiftSpeed;
        }
        place += body.Shift;
        body.High = body.High is { } last ? Mathf.MoveToward(last, high, 4 * step * Math.Max(1, speed)) : high;
        if (face is { } way && way.LengthSquared() > 0.0001f)
        {
            body.Direction = Mathf.LerpAngle(body.Direction, Mathf.Atan2(way.X, way.Y), 1 - Mathf.Exp(-TurnSpeed * step * Math.Max(1, speed)));
        }
        Advance(person, body, motion, motion == Move.Walk ? pace : 1, step * speed, new(place.X, body.High.Value, place.Y));

        if (body.Look is null || body.Age != Terra.Sim.Citizens.Body.Age(citizen, world.Now))
        {
            body.Age = Terra.Sim.Citizens.Body.Age(citizen, world.Now);
            body.Look = RomanLooks.Of(person.Id, citizen.Sex == Sex.Male, body.Age);
        }
        var hands = world.Get<Hands>(person);

        // A drink has no jar, and the bread of a meal is in the right hand. A log goes from the arms into the fire.
        var load = deed is Deed.Eat or Deed.Drink ? Load.None
            : deed == Deed.Kindle ? Load.Log
            : LoadOf(motion == Move.Take && doing != null ? doing.Act.Good : hands.Load);
        float? progress = motion is Move.Take or Move.Put && doing is { Until: > 0 }
            ? Mathf.Clamp((world.Now - 1 + clock.Blend - doing.Since) / (doing.Until - doing.Since), 0, 1)
            : Swing.Cycle(motion) is var beat and > 0 ? body.Progress / beat : null;
        return new(
            person.Id, new(place.X, body.High.Value, place.Y), body.Direction, body.Look,
            motion, progress, deed == Deed.Eat && motion != Move.Walk ? Tool.Bread : ToolOf(person, hands, motion), motion == Move.Sow ? Load.Basket : load);
    }

    private void Advance(Entity person, Body body, Move motion, float pace, float step, Vector3 place)
    {
        if (motion != body.Motion)
        {
            (body.Motion, body.Progress) = (motion, motion == Move.Walk ? 0 : SoftNoise.Hash(person.Id, 2, 350) * 0.4f);
        }
        var before = body.Progress;
        body.Progress += pace * step;
        if (Swing.Seconds(motion) is var beat and > 0 && Mathf.Floor(before / beat) != Mathf.Floor(body.Progress / beat))
        {
            Struck?.Invoke(new(person.Id, motion, body.Direction), place);
        }
        if (motion != Move.Walk)
        {
            Worked?.Invoke(person, motion, before, body.Progress, place);
        }
    }

    // The building of an action, when the person is in it. A meal has no target: the person eats where the food was.
    private BuildingView? PlaceOf(Act act, Vector2 at) => act.Deed == Deed.Eat
        ? city.Views.Values.FirstOrDefault(view => view.IsReady && IsInside(view, at))
        : city.Views.GetValueOrDefault(act.Target) is { } view && IsInside(view, at) ? view : null;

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

    // The home around a person who sleeps, eats or gets warm there. A meal has no target, so the place says it.
    private HomeView? HomeAround(Entity person, Deed deed, Vector2 at)
    {
        var world = clock.Shown;
        var id = FamilyWords.HomeOf(world, person.Id);
        var isHere = id != 0 && (deed != Deed.Wait || (world.TryGet<Errand>(person, out var errand) && errand.Kind == ErrandKind.Warm))
            && (deed != Deed.Sleep || world.Get<Doing>(person).Act.Target == id);
        return isHere && city.Views.TryGetValue(id, out var view) && view.IsReady && IsInside(view, at)
            ? new(id, view.Building, view.Model, view.Transform)
            : null;
    }

    // Two people never use one bed place or one stool. The lower number of a person comes first.
    private void ShareHomes()
    {
        var world = clock.Shown;
        if (_sharedAt == world.Now)
        {
            return;
        }
        _sharedAt = world.Now;
        _atHome.Clear();
        var used = new Dictionary<int, (int Bed, int Seat)>();
        foreach (var (person, resident) in world.All<Resident>())
        {
            var (bed, seat) = used.GetValueOrDefault(resident.Home);
            _atHome[person.Id] = (bed, seat);
            var sits = world.TryGet<Doing>(person, out var doing) && doing.Act.Deed is Deed.Eat or Deed.Wait;
            used[resident.Home] = (bed + 1, sits ? seat + 1 : seat);
        }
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
        if (deed == Deed.Kindle)
        {
            return view.Model.Work(0);
        }
        if (deed == Deed.Eat)
        {
            // Beside the food, and not all at one point.
            var aside = (SoftNoise.Hash(person.Id, view.Building.Column, 352) - 0.5f) * 0.8f;
            return view.Model.Marker("Store") * new Transform3D(Basis.Identity, new(aside, 0, 0.3f));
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

    private Tool ToolOf(Entity person, Hands hands, Move motion)
    {
        if (motion == Move.Hammer)
        {
            return Tool.Hammer;
        }
        var home = hands.HasTool ? PersonWords.ToolOf(clock.Shown, person.Id) : null;
        if (home is null && (!hands.HasTool || motion is Move.Chop or Move.DigStone or Move.Harvest))
        {
            // A tool from a store is what the work needs.
            return motion switch { Move.Chop => Tool.Axe, Move.DigStone => Tool.Pick, Move.Harvest => Tool.Sickle, _ => Tool.None };
        }
        return home switch
        {
            BuildingType.Quarry => Tool.Pick,
            BuildingType.Farm => motion == Move.Harvest ? Tool.Sickle : motion == Move.Sow ? Tool.None : Tool.Hoe,
            BuildingType.WoodCamp => Tool.Axe,
            _ => Tool.Hammer,
        };
    }

    private static Move MotionOf(Deed deed) => deed switch
    {
        Deed.Chop => Move.Chop,
        Deed.Build or Deed.Demolish => Move.Hammer,
        Deed.Sow => Move.Sow,
        Deed.Harvest => Move.Harvest,
        Deed.Dig => Move.DigStone,
        Deed.Grind => Move.Grind,
        Deed.Bake => Move.Knead,
        Deed.DrawWater => Move.DrawWater,
        Deed.Take or Deed.Drink => Move.Take,
        Deed.Put or Deed.Kindle => Move.Put,
        Deed.Sleep => Move.Sleep,
        _ => Move.Idle,
    };

    private static Load LoadOf(Good good) => good switch
    {
        Good.Wood => Load.Log,
        Good.Stone => Load.Block,
        Good.Grain or Good.Flour => Load.Sack,
        Good.Water => Load.Amphora,
        Good.Bread => Load.BreadBasket,
        _ => Load.None,
    };

    private static Vector2 Metres(Position at) => new(at.X / 1000f, at.Z / 1000f);

    private sealed record HomeView(int Id, Building Building, BuildingModel Model, Transform3D Transform);

    // What the picture remembers of a person from one frame to the next one.
    private sealed class Body
    {
        public Vector2 Shift { get; set; }

        public float? High { get; set; }

        public float Direction { get; set; }

        public Move Motion { get; set; }

        public Look? Look { get; set; }

        public int Age { get; set; }

        public float Progress { get; set; }
    }
}

/// <summary>A body that the player leads.</summary>
/// <param name="Person">The number of the person.</param>
/// <param name="Place">In metres. Y is south.</param>
/// <param name="Speed">In metres of a second.</param>
/// <param name="Direction">The side of the face, or null to look where the body goes.</param>
/// <param name="IsAtEyes">The camera is at the eyes.</param>
internal readonly record struct LedBody(int Person, Vector2 Place, Vector2 Speed, float? Direction, bool IsAtEyes);

/// <summary>One hit of a tool.</summary>
internal readonly record struct Blow(int Person, Move Motion, float Direction);

/// <summary>The rhythm of a work, for the arm and for the sound. In each animation, the hit is at the end of the stroke.</summary>
internal static class Swing
{
    /// <summary>The seconds of one stroke, or 0 for a motion with no hit.</summary>
    public static float Seconds(Move motion) => motion switch
    {
        Move.Chop => 1.5f,
        Move.DigStone => 1.68f,
        Move.Hammer => 0.84f,
        _ => 0,
    };

    /// <summary>The seconds of one turn of a motion that has a sound, with a hit or not. The others go at their own time.</summary>
    public static float Cycle(Move motion) => motion switch
    {
        Move.Harvest => 2.4f,
        Move.Sow => 2.2f,
        Move.Knead => 1.5f,
        Move.DrawWater => 1.9f,
        _ => Seconds(motion),
    };
}
