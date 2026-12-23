using Godot;
using Terra.Game.Buildings;
using Terra.Game.Camera;
using Terra.Game.Goods;
using Terra.Game.Land;
using Terra.Game.People;
using Terra.Play.Cities;
using Terra.Play.Direct;
using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;

namespace Terra.Game.Play;

/// <summary>
/// The player is one of the people. W, A, S and D walk, the mouse looks, E or the left button works, the wheel chooses
/// another work, V changes the view and Esc leaves. It takes each key first, so the keys of the city do nothing.
/// </summary>
internal sealed partial class DirectControl(PlayState play, LandView land, PeopleView people, GoodsView goods) : Node
{
    // After an action, the answer of the rules needs a moment. The same press must not take the next thing.
    private const float Rest = 0.45f;
    private const float SecondsToWork = 0.7f;
    private const float SecondsBetweenLooks = 0.1f;
    private const float NearWell = 4.5f;
    private const float HalfBeam = 0.45f;
    private const float CameraToGround = 0.3f;
    private const float Trunk = 0.6f;
    private const float LongestArm = (Reach.Arm - 60) / 1000f;

    private readonly MouseHand _hand = new();
    private BodyCamera _camera = null!;
    private (int Id, BuildingView? View) _well;
    private bool _isAtWell;
    private bool _isAtWork;
    private float _toWork;
    private Lead? _lead;
    private string _wanted = "";
    private Vector3 _feet;
    private float _tall = 1.7f;
    private float _rest;
    private bool _isLong;
    private float _sinceLook;

    public DirectControl()
        : this(null!, null!, null!, null!)
    {
    }

    /// <summary>The number of the person, or 0.</summary>
    public int Person => _lead?.Puppet.Person ?? 0;

    /// <summary>The place of the body, in metres. Y is south.</summary>
    public Vector2 Place => _lead?.Puppet is { } puppet ? new(puppet.Place.X, puppet.Place.Y) : default;

    public Vector2 Front => _camera.Front;

    public Hand Hand { get; private set; } = new([], "", false);

    /// <summary>The number of the choice that the key does now, or -1.</summary>
    public int Pick { get; private set; } = -1;

    /// <summary>How far the work of this moment is, or null.</summary>
    public float? Progress { get; private set; }

    public bool IsFirstPerson => _camera.IsFirstPerson;

    public override void _Ready()
    {
        AddChild(_camera = new BodyCamera(play.Camera, IsFree));
        play.Led += person => Start(person, _camera.IsFirstPerson);
    }

    public override void _ExitTree() => _hand.Release();

    /// <summary>The player becomes this person.</summary>
    public void Start(int person, bool isFirstPerson)
    {
        if (_lead is not null || !play.World.Has<Citizen>(new(person)) || play.World.IsForeign(person))
        {
            return;
        }
        if (play.Party?.LedBy(person) is { } leader)
        {
            play.Say(play.Texts["together.led", leader]);
            return;
        }
        _lead = new(play.Clock, play.Texts, person);
        play.SetMode(Mode.Leading);
        _camera.IsFirstPerson = isFirstPerson;
        _camera.Enter();
        (_wanted, _rest, _sinceLook, _isLong, Progress) = ("", 0, 1, false, null);
        _hand.Take();
    }

    /// <summary>The person of the player can die or go away. Then the city comes back.</summary>
    public void AfterTick()
    {
        if (_lead is { IsOver: true })
        {
            Leave();
        }
        else if (_lead is not null && play.Party?.LedBy(Person) is { } leader)
        {
            // Another player took the same body a moment earlier.
            Leave();
            play.Say(play.Texts["together.led", leader]);
        }
    }

    /// <summary>A blow of a tool. The player feels the own ones.</summary>
    public void Feel(int person)
    {
        if (person == Person)
        {
            _camera.Kick();
        }
    }

    public override void _Notification(int what)
    {
        if (what == (int)NotificationApplicationFocusOut)
        {
            _hand.Release();
        }
        else if (what == (int)NotificationApplicationFocusIn && _lead is not null)
        {
            // The click that brings the window back is no work.
            _hand.Take();
            _rest = Rest;
        }
    }

    public override void _Input(InputEvent @event)
    {
        if (_lead is null)
        {
            return;
        }
        switch (@event)
        {
            case InputEventMouseMotion motion:
                var pixels = _hand.Read(motion);
                _toWork = pixels == Vector2.Zero ? _toWork : 0;
                _camera.Look(pixels);
                break;
            case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }:
                Act();
                break;
            case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelUp or MouseButton.WheelDown } wheel:
                Choose(wheel.ButtonIndex == MouseButton.WheelUp ? -1 : 1);
                break;
            case InputEventMouseButton:
                break;
            case InputEventKey { Pressed: true } key when !Press(key):
            case InputEventKey { Pressed: false }:
            case not InputEventKey:
                return;
        }
        GetViewport().SetInputAsHandled();
    }

    /// <summary>Moves the body of this picture, before the people are drawn.</summary>
    public void Move(double delta)
    {
        if (_lead?.Puppet is not { } puppet)
        {
            people.Led = null;
            return;
        }
        if (play.Clock.Failure is not null)
        {
            Leave();
            return;
        }
        var seconds = play.Clock.IsPaused ? 0 : (float)delta;
        _rest -= seconds;
        var way = play.Clock.IsPaused ? Vector2.Zero : Way();
        var rules = people.PlaceOf(new(puppet.Person));
        foreach (var act in puppet.Update(new(way.X, way.Y), seconds, new(rules.X, rules.Y)))
        {
            play.Clock.Give(new Perform(puppet.Person, act));
        }
        people.Led = new(
            puppet.Person, new(puppet.Place.X, puppet.Place.Y), new(puppet.Speed.X, puppet.Speed.Y),
            _camera.IsFirstPerson ? _camera.Turn + Mathf.Pi : null, _camera.IsAtEyes);
        _sinceLook += (float)delta;
        if (_sinceLook >= SecondsBetweenLooks)
        {
            _sinceLook = 0;
            See(puppet);
        }
    }

    /// <summary>Follows the body with the camera, after the people are drawn.</summary>
    public void Look(double delta)
    {
        if (_lead?.Puppet is { } puppet)
        {
            foreach (var figure in people.Figures)
            {
                if (figure.Id == puppet.Person)
                {
                    (_feet, _tall) = (figure.Place, figure.Look.Height);
                    LookAtTheWork(figure, (float)delta);
                    break;
                }
            }
            play.Camera.Jump(new(_feet.X, _feet.Z));
        }
        var house = HouseAt(_feet.X, _feet.Z)?.Id ?? 0;
        if (_lead is not null)
        {
            // From the eyes, a house is whole. From behind, its roof would hide the body.
            LookAtTheWell();
            play.City.OnlyOpen = _camera.IsFirstPerson ? 0 : Math.Max(house, _well.Id);
        }
        _camera.Follow(_feet, _tall, house != 0, _isLong, (float)delta);
        people.IsNear = _camera.IsActive;
    }

    /// <summary>Gives the body back. The person goes on with the own work.</summary>
    private void Leave()
    {
        if (_lead is not { } lead)
        {
            return;
        }
        (_lead, people.Led, play.City.OnlyOpen) = (null, null, null);
        play.SetMode(Mode.Normal);
        play.Say(lead.End());
        _camera.Leave();
        _hand.Release();
    }

    private bool Press(InputEventKey key)
    {
        switch (key.PhysicalKeycode == Key.None ? key.Keycode : key.PhysicalKeycode)
        {
            case Key.Escape:
                Leave();
                return true;
            case Key.E when !key.Echo:
                Act();
                return true;
            case Key.V when !key.Echo:
                _camera.IsFirstPerson = !_camera.IsFirstPerson;
                return true;
            case Key.Space when !key.Echo:
                play.TogglePause();
                return true;
            case Key.M or (>= Key.F1 and <= Key.F35):
                // The sound and the window have the same keys as always.
                return false;
        }
        return true;
    }

    // At the start of a work, the eyes turn to it with the body. Then the player looks where the player wants.
    private void LookAtTheWork(PersonView figure, float seconds)
    {
        var isAtWork = _camera.IsFirstPerson && figure.IsAtWork;
        _toWork = isAtWork && !_isAtWork ? SecondsToWork : _toWork - seconds;
        if (isAtWork && _toWork > 0)
        {
            _camera.Face(new(Mathf.Sin(figure.Turn), Mathf.Cos(figure.Turn)), Swing.Tilt(figure.Move));
        }
        _isAtWork = isAtWork;
    }

    private void See(Puppet puppet)
    {
        var front = _camera.Front;
        Hand = _lead!.Work.Look(puppet.Exact, new(front.X, front.Y));
        Progress = _lead.Work.Progress();

        // To take a log is too short for a move of the camera.
        _isLong = Progress is not null && play.World.TryGet<Doing>(new(puppet.Person), out var doing) && doing.Until == 0;
        var wanted = Hand.Choices.ToList().FindIndex(choice => choice.Text == _wanted);
        _wanted = wanted < 0 ? "" : _wanted;
        Pick = wanted >= 0 ? wanted : Hand.IsSure ? 0 : -1;
    }

    private void Choose(int step)
    {
        if (Hand.Choices.Count > 0)
        {
            Pick = Pick < 0 ? (step > 0 ? 0 : Hand.Choices.Count - 1) : (Pick + step + Hand.Choices.Count) % Hand.Choices.Count;
            _wanted = Hand.Choices[Pick].Text;
        }
    }

    private void Act()
    {
        if (_lead?.Puppet is not { } puppet || _rest > 0 || puppet.IsWaiting || play.Clock.IsPaused || Progress is not null)
        {
            return;
        }
        See(puppet);
        if (Pick >= 0)
        {
            var act = Hand.Choices[Pick].Act;
            var stand = people.StandFor(act, Place, _camera.IsFirstPerson);
            if (stand is { } place && play.World.TryGet<Position>(new(act.Target), out var at))
            {
                // The arm of the rules is short. The rest of the way is only for the picture.
                var target = new Vector2(at.X / 1000f, at.Z / 1000f);
                stand = target + (place - target).LimitLength(LongestArm);
            }
            puppet.Do(act, stand is { } goal ? new(goal.X, goal.Y) : null);
            (_rest, _wanted) = (Rest, "");
        }
    }

    private Vector2 Way()
    {
        static float Axis(Key more, Key less) => (Input.IsPhysicalKeyPressed(more) ? 1 : 0) - (Input.IsPhysicalKeyPressed(less) ? 1 : 0);
        var side = Mathf.Clamp(Axis(Key.D, Key.A) + Axis(Key.Right, Key.Left), -1, 1);
        var ahead = Mathf.Clamp(Axis(Key.W, Key.S) + Axis(Key.Up, Key.Down), -1, 1);
        var front = _camera.Front;
        return ((front * ahead) + (new Vector2(-front.Y, front.X) * side)).LimitLength();
    }

    // The camera stays over the ground and out of the houses and the trunks.
    private bool IsFree(Vector3 eyes, Vector3 place) =>
        place.Y > land.SurfaceAt(place.X, place.Z) + CameraToGround
        && !land.TreeNear(new(place.X, place.Z), Trunk)
        && !goods.Hides(eyes, place)
        && !HidesBehindWell(place)
        && !HidesBehindRock(eyes, place)
        && !(BuildingAt(place.X, place.Z) is { } house && house.Id != _well.Id && place.Y < house.View.Position.Y + (house.View.Model.Height * 0.95f));

    // The roof of a well would hide a body beside it, so it opens. Who steps up to the well also gets a free view of it.
    private void LookAtTheWell()
    {
        var feet = new Vector2(_feet.X, _feet.Z);
        Vector2 To(BuildingView view) => new Vector2(view.Position.X, view.Position.Z) - feet;
        var (id, well) = play.City.Views.Where(item => item.Value is { IsReady: true, Building.Type: BuildingType.Well })
            .OrderBy(item => To(item.Value).LengthSquared()).FirstOrDefault(item => To(item.Value).Length() < NearWell);
        var isUp = well?.Building.Covers(new(Mathf.FloorToInt(feet.X / 2), Mathf.FloorToInt(feet.Y / 2))) == true;
        if (isUp && !_isAtWell)
        {
            _camera.Face(To(well!));
        }
        (_well, _isAtWell) = ((id, well), isUp);
    }

    // The posts and the beam of a well stand in one line. The camera must not touch them, but it can go through the rest.
    private bool HidesBehindWell(Vector3 place)
    {
        if (_well.View is not { } well)
        {
            return false;
        }
        var inside = well.Transform.AffineInverse() * place;
        return Mathf.Abs(inside.Z) < HalfBeam && well.Model.Ground.HasPoint(new(inside.X, inside.Z)) && inside.Y < well.Model.Height;
    }

    // A quarry has no room, but its rock is higher than a body.
    private bool HidesBehindRock(Vector3 eyes, Vector3 place)
    {
        var cell = new Cell(Mathf.FloorToInt(_feet.X / 2), Mathf.FloorToInt(_feet.Z / 2));
        if (play.City.Views.Values.FirstOrDefault(view => view.Building.Type == BuildingType.Quarry && view.Building.Covers(cell)) is not { } quarry)
        {
            return false;
        }
        var site = quarry.Transform.AffineInverse();
        var (from, to) = (site * eyes, site * place);
        return quarry.Model.FarTo(from, (to - from).Normalized()) < from.DistanceTo(to) + CameraToGround;
    }

    // A well has no walls, so the camera stays behind the body.
    private (int Id, BuildingView View)? HouseAt(float x, float z) =>
        BuildingAt(x, z) is { View.Building.Type: not BuildingType.Well } house ? house : null;

    // The place is between the walls of a house. The yard and a porch before the door are still outside.
    private (int Id, BuildingView View)? BuildingAt(float x, float z)
    {
        var cell = new Cell(Mathf.FloorToInt(x / 2), Mathf.FloorToInt(z / 2));
        foreach (var (id, view) in play.City.Views)
        {
            if (view.IsReady && view.Building.Covers(cell))
            {
                var place = view.Transform.AffineInverse() * new Vector3(x, view.Position.Y, z);
                return view.Model.Room.HasPoint(new(place.X, place.Z)) && place.Z < view.Model.Marker("Door").Origin.Z ? (id, view) : null;
            }
        }
        return null;
    }
}
