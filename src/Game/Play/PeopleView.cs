using Godot;
using Terra.Game.Buildings;
using Terra.Game.Land;
using Terra.Game.People;
using Terra.Play.Cities;
using Terra.Play.Diplomacy;
using Terra.Play.Fights;
using Terra.Play.Time;
using Terra.Play.Words;
using Terra.Play.Work;
using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Knowledge;
using Terra.Sim.Terrain;
using Terra.Sim.Work;

namespace Terra.Game.Play;

/// <summary>
/// Turns the people of the rules into the people of the picture: the place between two ticks, the side to look at, and the motion.
/// A worker in a building goes to a work place of the model, because the rules only know that the person is inside.
/// </summary>
internal sealed class PeopleView(GameClock clock, LandView land, CityView city, Crowd crowd, FightView fights)
{
    private const float TurnSpeed = 9;
    private const float ShiftSpeed = 3.2f;

    // A body slides over a shorter way. For a longer one, the feet walk.
    private const float Slide = 0.35f;

    // Another person can be faster, so a body never slides back to a place that it left.
    private readonly Dictionary<int, Body> _bodies = [];
    private readonly Strokes _strokes = new(land, crowd);
    private readonly SiteWays _ways = new(city);
    private readonly List<PersonView> _figures = [];
    private readonly List<(Blow Blow, Vector3 Feet)> _blows = [];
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

        // The crowd draws one picture behind, so a blow of the last picture is on the screen now.
        _blows.ForEach(blow => Struck?.Invoke(blow.Blow, blow.Feet));
        _blows.Clear();
        ShareHomes();
        foreach (var (person, citizen) in world.All<Citizen>())
        {
            if (!_bodies.TryGetValue(person.Id, out var body))
            {
                _bodies[person.Id] = body = new() { Direction = person.Id * 2.4f };
            }
            var figure = Draw(person, citizen, body, step, speed);
            _figures.Add(figure);
            fights.Remember(person, figure);
        }
        // The clock already moves the people smoothly between two ticks, also when a tick is slow. So the crowd gets the
        // place of this picture, and a "tick" of the crowd is one picture.
        crowd.Speed = speed;
        crowd.TickSeconds = Mathf.Max(0.0001f, step * speed);
        crowd.AtEyes = Led is { IsAtEyes: true } led ? led.Person : 0;
        crowd.IsNear = IsNear;
        crowd.Show(fights.WithTheDead(_figures, crowd.GetViewport().GetCamera3D()));
        if (_bodies.Count > _figures.Count)
        {
            foreach (var gone in _bodies.Keys.Where(id => !world.Has<Citizen>(new(id))).ToList())
            {
                _bodies.Remove(gone);
                _ways.Forget(gone);
            }
        }
    }

    /// <summary>Where the body that the player leads stands for this action, or null when any place is good.</summary>
    public Vector2? StandFor(Act act, Vector2 from, bool isAtEyes) => _strokes.For(act, from, HeightOf(Led?.Person ?? 0), isAtEyes, Motions.HasNoAxe(clock.Shown, Led?.Person ?? 0)) is { } stance
        ? new(stance.Place.X, stance.Place.Y)
        : null;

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
        var pose = fights.Pose(person, place, led?.Speed ?? ((now - before) * Terra.Sim.Core.World.TicksPerSecond));
        if (pose is { } fight && doing?.Act.Deed != Deed.Train)
        {
            return Fight(person, citizen, body, fight, place, led?.Speed ?? (now - before), step * Math.Max(1, speed), led);
        }
        var deed = doing?.Act.Deed ?? Deed.Wait;
        var home = pace > 0.05f || deed is not (Deed.Eat or Deed.Sleep or Deed.Wait) ? null : HomeAround(person, deed, now);
        var seat = home is null || deed == Deed.Sleep ? null : HomePlaces.Seat(home.Model, _atHome[person.Id].Seat);
        var motion = pace > 0.05f ? Move.Walk : seat is null ? Motions.Of(deed, Motions.HasNoAxe(clock.Shown, person.Id)) : deed == Deed.Eat ? Move.Eat : Move.Sit;

        if (motion != Move.Hammer)
        {
            _strokes.Leave(person.Id);
        }

        Vector2? face = pace > 0.05f ? now - before : null;
        var goal = Vector2.Zero;
        var high = land.HeightAt(place.X, place.Y);
        if (home is not null)
        {
            var spot = home.Transform * (deed == Deed.Sleep
                ? HomePlaces.Bed(home.Model, _atHome[person.Id].Bed)
                : seat ?? home.Model.Work(0));
            goal = new Vector2(spot.Origin.X, spot.Origin.Z) - place;
            face = new(spot.Basis.Z.X, spot.Basis.Z.Z);
            high = Mathf.Max(high, spot.Origin.Y);
        }
        else if (doing != null && motion != Move.Walk && PlaceOf(doing.Act, now) is { } view)
        {
            var spot = view.Transform * (Swing.Seconds(motion) > 0
                ? _strokes.At(view, motion, motion == Move.Hammer ? person.Id : NumberOf(person, new(doing.Act.Target)), doing.Act.Target, HeightOf(person.Id), led is { IsAtEyes: true })
                : Spot(view, person, deed));
            goal = new Vector2(spot.Origin.X, spot.Origin.Z) - place;
            var look = spot.Basis.Z;
            face = new(look.X, look.Z);
            high = Mathf.Max(high, spot.Origin.Y);
        }
        else if (doing != null && deed == Deed.Chop && motion != Move.Walk && StanceOf(person, doing.Act, place, led) is { } stance)
        {
            goal = new Vector2(stance.Place.X, stance.Place.Y) - place;
            face = new(Mathf.Sin(stance.Direction), Mathf.Cos(stance.Direction));
        }
        else if (Under(now) is { } floor)
        {
            high = Mathf.Max(high, floor);
        }
        else if (doing is { Act.Target: > 0 } && motion != Move.Walk && world.TryGet<Position>(new(doing.Act.Target), out var target))
        {
            face = Metres(target) - place;
        }

        if (motion == Move.Idle && MessengerWords.IsWaiting(world, person.Id) && DoorAt(now) is { } door)
        {
            // The messenger looks from the door to the people, and not at the wall.
            face = door;
        }
        if (led is { Direction: { } side } && (motion == Move.Walk || face is null))
        {
            face = new(Mathf.Sin(side), Mathf.Cos(side));
        }

        var isAround = led is null && home is null && _ways.Start(person.Id, motion, doing?.Act.Target ?? 0, now);
        if (isAround)
        {
            var from = body.At ?? (motion == Move.Hammer ? place + goal : _ways.Beside(person.Id, place));
            var far = (ShiftSpeed + pace) * step * speed;
            var next = _ways.Next(person.Id, from, motion == Move.Hammer ? place + goal : place, motion == Move.Hammer ? face : null, far);
            var made = next - from;

            // Legs move only when the body does. A pause keeps the last picture.
            var goes = far > 0 ? made.LengthSquared() > 1e-6f * far : body.Motion == Move.Walk;
            body.Shift = next - place;
            if (goes)
            {
                (motion, pace, face) = far > 0 ? (Move.Walk, made.Length() / (step * speed), made) : (Move.Walk, pace, (Vector2?)null);
            }
            else if (motion != Move.Hammer)
            {
                (motion, face) = motion is Move.Put or Move.Take ? (motion, place - next) : (Move.Idle, (Vector2?)null);
                high = body.High ?? high;
            }
        }
        else
        {
            body.Shift = body.Shift.MoveToward(goal, ShiftSpeed * step * Math.Max(1, speed));
        }
        if (!isAround && body.Shift.DistanceTo(goal) > (Swing.Seconds(motion) > 0 ? Slide : 0) && motion != Move.Walk)
        {
            // On the way to the work place, inside the building.
            (motion, face) = (Move.Walk, goal - body.Shift);
            pace = ShiftSpeed;
        }
        place += body.Shift;
        body.At = place;
        high = isAround && motion == Move.Walk ? land.HeightAt(place.X, place.Y) : high;
        body.High = body.High is { } last ? Mathf.MoveToward(last, high, 4 * step * Math.Max(1, speed)) : high;
        if (face is { } way && way.LengthSquared() > 0.0001f)
        {
            body.Direction = Mathf.LerpAngle(body.Direction, Mathf.Atan2(way.X, way.Y), 1 - Mathf.Exp(-TurnSpeed * step * Math.Max(1, speed)));
        }
        var turned = Swing.InAction(motion, doing, world.Now - 1 + clock.Blend, SoftNoise.Hash(person.Id, 2, 350));
        Advance(person, body, motion, motion == Move.Walk ? pace : 1, step * speed, turned, new(place.X, body.High.Value, place.Y), led is { IsAtEyes: true });

        var clothes = LookOf(person, citizen, body);
        var hands = world.Get<Hands>(person);

        // A drink has no jar, and the bread of a meal is in the right hand. A log goes from the arms into the fire.
        var load = deed is Deed.Eat or Deed.Drink ? Load.None
            : deed == Deed.Kindle ? Load.Log
            : Motions.LoadOf(motion == Move.Take && doing != null ? doing.Act.Good : hands.Load);
        float? progress = motion is Move.Take or Move.Put && doing is { Until: > 0 }
            ? Mathf.Clamp((world.Now - 1 + clock.Blend - doing.Since) / (doing.Until - doing.Since), 0, 1)
            : Swing.Cycle(motion) is var beat and > 0 ? body.Progress / beat : null;
        return new(
            person.Id, new(place.X, body.High.Value, place.Y), body.Direction, clothes,
            motion == Move.Ready ? Held.MotionOf(pose!.Value.Move) : motion, motion == Move.Ready ? pose!.Value.Progress : progress, deed == Deed.Eat && motion != Move.Walk ? Tool.Bread : Motions.ToolOf(world, person, motion), motion == Move.Sow ? Load.Basket : load, Held.LeftOf(world, person, hands));
    }

    // Everything of a fight comes from the rules, so the body keeps nothing of its work.
    private PersonView Fight(Entity person, Citizen citizen, Body body, FightPose pose, Vector2 place, Vector2 way, float step, LedBody? led)
    {
        _strokes.Leave(person.Id);
        (body.Motion, body.Progress) = (Move.Ready, 0);
        var face = pose.Face is { } front ? new Vector2(front.X, front.Y) : way;
        if (led is { Direction: { } side })
        {
            face = new(Mathf.Sin(side), Mathf.Cos(side));
        }
        body.Shift = body.Shift.MoveToward(face.Normalized() * pose.Lean, ShiftSpeed * step);
        var high = Mathf.Max(land.HeightAt(place.X, place.Y), Under(place) ?? float.MinValue);
        body.High = body.High is { } last ? Mathf.MoveToward(last, high, 4 * step) : high;
        if (face.LengthSquared() > 0.0001f)
        {
            body.Direction = Mathf.LerpAngle(body.Direction, Mathf.Atan2(face.X, face.Y), 1 - Mathf.Exp(-TurnSpeed * step));
        }
        var (world, motion, hands) = (clock.Shown, Held.MotionOf(pose.Move), clock.Shown.Get<Hands>(person));
        return new(
            person.Id, new(place.X + body.Shift.X, body.High.Value, place.Y + body.Shift.Y), body.Direction, LookOf(person, citizen, body), motion, pose.Progress,
            Motions.ToolOf(world, person, motion), motion == Move.Run ? Motions.LoadOf(hands.Load) : Load.None, Held.LeftOf(world, person, hands), pose.Slip);
    }

    private Look LookOf(Entity person, Citizen citizen, Body body)
    {
        var age = Terra.Sim.Citizens.Body.Age(citizen, clock.Shown.Now);
        if (body.Look is null || body.Age != age)
        {
            (body.Age, body.Look) = (age, Looks.Of(clock.Shown, person.Id, citizen.Sex == Sex.Male, age));
        }
        return body.Look;
    }

    private void Advance(Entity person, Body body, Move motion, float pace, float step, float? turned, Vector3 place, bool isAtEyes)
    {
        if (motion != body.Motion)
        {
            (body.Motion, body.Progress) = (motion, motion == Move.Walk ? 0 : turned ?? SoftNoise.Hash(person.Id, 2, 350) * 0.4f);
        }
        var before = body.Progress;
        body.Progress = turned ?? body.Progress + (pace * step);
        if (Swing.Seconds(motion) is var beat and > 0 && Mathf.Floor(before / beat) != Mathf.Floor(body.Progress / beat))
        {
            _blows.Add((new(person.Id, motion, _strokes.Edge(motion, place, body.Direction, HeightOf(person.Id), isAtEyes, motion == Move.Hammer && Motions.HasStone(clock.Shown, person)), body.Direction), place));
        }
        Worked?.Invoke(person, motion, before, body.Progress, place);
    }

    // Two people at one tree do not stand in each other. The player chooses the own side.
    private Stance? StanceOf(Entity person, Act act, Vector2 from, LedBody? led)
    {
        if (led is null && clock.Shown.TryGet<Position>(new(act.Target), out var tree))
        {
            var middle = Metres(tree);
            from = middle + (from - middle).Rotated((SoftNoise.Hash(person.Id, act.Target, 353) - 0.5f) * 1.6f);
        }
        return _strokes.For(act, from, HeightOf(person.Id), led is { IsAtEyes: true }, Motions.HasNoAxe(clock.Shown, person.Id));
    }

    private float HeightOf(int person) => _bodies.GetValueOrDefault(person)?.Look?.Height ?? 1.7f;

    // The building of an action, when the person is in it. A meal has no target: the person eats where the food was.
    private BuildingView? PlaceOf(Act act, Vector2 at) => act.Deed == Deed.Eat
        ? city.Views.Values.FirstOrDefault(view => view.IsReady && IsInside(view, at))
        : city.Views.GetValueOrDefault(act.Target) is { } view && IsInside(view, at) ? view : null;

    // The way out of the building whose door is at this place.
    private Vector2? DoorAt(Vector2 at) =>
        city.Views.Values.Select(view => view.Building).FirstOrDefault(building => building.Entrance == new Cell((int)(at.X / 2), (int)(at.Y / 2))) is { } home
            ? new(home.Entrance.Center.X - home.Middle.X, home.Entrance.Center.Z - home.Middle.Z)
            : null;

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

    // Each worker of a workshop has an own place.
    private Transform3D Spot(BuildingView view, Entity person, Deed deed)
    {
        if (deed == Deed.Kindle)
        {
            return view.Model.Work(0);
        }
        if (deed == Deed.Learn)
        {
            // The first place is for the teacher.
            return view.Model.Work(1 + Schools.Pupils(clock.Shown, new(clock.Shown.Get<Doing>(person).Act.Target)).TakeWhile(pupil => pupil != person).Count());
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
        return view.Model.Work(NumberOf(person, new(clock.Shown.Get<Doing>(person).Act.Target)));
    }

    // The number of a worker between the others of the same place. A person with no job there comes after them.
    private int NumberOf(Entity person, Entity place) =>
        clock.Shown.All<Job>().Where(item => item.Component.Workplace == place.Id).TakeWhile(item => item.Entity != person).Count();

    private static Vector2 Metres(Position at) => new(at.X / 1000f, at.Z / 1000f);

    private sealed record HomeView(int Id, Building Building, BuildingModel Model, Transform3D Transform);

    // What the picture remembers of a person from one frame to the next one.
    private sealed class Body
    {
        public Vector2 Shift { get; set; }

        // The place in the last picture.
        public Vector2? At { get; set; }

        public float? High { get; set; }

        public float Direction { get; set; }

        public Move Motion { get; set; }

        public Look? Look { get; set; }

        public int Age { get; set; }

        public float Progress { get; set; }
    }
}
