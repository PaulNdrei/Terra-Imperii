using Godot;
using Terra.Game.Buildings;
using Terra.Game.Camera;
using Terra.Game.Land;
using Terra.Game.Shell;
using Terra.Play.Direct;
using Terra.Play.Words;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;

namespace Terra.Game.Play;

/// <summary>
/// The player is one of the people. W, A, S and D walk, the mouse looks, E or the left button works, the wheel chooses
/// another work, V changes the view and Esc leaves. It takes each key first, so the keys of the city do nothing.
/// </summary>
internal sealed partial class DirectControl(PlayState play, LandView land, PeopleView people) : Node
{
    // After an action, the answer of the rules needs a moment. The same press must not take the next thing.
    private const float Rest = 0.45f;
    private const float SecondsBetweenLooks = 0.1f;
    private const float CameraToGround = 0.3f;

    private readonly bool _isTest = Arguments.Value("robot") is not null || Arguments.Value("lead") is not null;
    private BodyCamera _camera = null!;
    private Puppet? _puppet;
    private Handwork? _work;
    private string _name = "";
    private string _wanted = "";
    private (int Speed, bool IsPaused) _before;
    private Vector3 _feet;
    private float _tall = 1.7f;
    private float _rest;
    private float _sinceLook;

    public DirectControl()
        : this(null!, null!, null!)
    {
    }

    /// <summary>The number of the person, or 0.</summary>
    public int Person => _puppet?.Person ?? 0;

    /// <summary>The place of the body, in metres. Y is south.</summary>
    public Vector2 Place => _puppet is { } puppet ? new(puppet.Place.X, puppet.Place.Y) : default;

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

    public override void _ExitTree() => Input.MouseMode = Input.MouseModeEnum.Visible;

    /// <summary>The body is in this building.</summary>
    public bool IsIn(int building) => _puppet is { } puppet && !_camera.IsFirstPerson && HouseAt(puppet.Place.X, puppet.Place.Y)?.Id == building;

    /// <summary>The player becomes this person.</summary>
    public void Start(int person, bool isFirstPerson)
    {
        if (_puppet is not null || !play.World.Has<Citizen>(new(person)))
        {
            return;
        }
        (_puppet, _work) = (new(play.World, person), new(play.World, play.Texts, person));
        _name = PersonWords.Name(play.World, person);
        _before = (play.Clock.Speed, play.Clock.IsPaused);
        play.SetSpeed(1);
        play.Clock.Give(new TakeControl(person));
        play.SetMode(Mode.Leading);
        _camera.IsFirstPerson = isFirstPerson;
        _camera.Enter();
        (_wanted, _rest, _sinceLook) = ("", 0, 1);
        if (!_isTest)
        {
            // The robot must not hold the mouse of a real person.
            Input.MouseMode = Input.MouseModeEnum.Captured;
        }
    }

    /// <summary>Gives the body back. The person goes on with the own work.</summary>
    public void Leave() => End("control.left");

    /// <summary>The person of the player can die or go away. Then the city comes back.</summary>
    public void AfterTick()
    {
        if (_puppet is { } puppet && !play.World.Has<Citizen>(new(puppet.Person)))
        {
            End("control.gone");
        }
    }

    public override void _Input(InputEvent @event)
    {
        if (_puppet is null)
        {
            return;
        }
        switch (@event)
        {
            case InputEventMouseMotion motion:
                _camera.Look(motion.ScreenRelative);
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
        if (_puppet is not { } puppet)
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
        if (_puppet is { } puppet)
        {
            foreach (var figure in people.Figures)
            {
                if (figure.Id == puppet.Person)
                {
                    (_feet, _tall) = (figure.Place, figure.Look.Height);
                    break;
                }
            }
            play.Camera.Jump(new(_feet.X, _feet.Z));
        }
        _camera.Follow(_feet, _tall, HouseAt(_feet.X, _feet.Z) is not null, (float)delta);
    }

    private void End(string words)
    {
        if (_puppet is not { } puppet)
        {
            return;
        }
        if (play.World.Has<Citizen>(new(puppet.Person)))
        {
            play.Clock.Give(new ReleaseControl(puppet.Person));
        }
        (_puppet, _work, people.Led) = (null, null, null);
        (play.Clock.Speed, play.Clock.IsPaused) = _before;
        play.SetMode(Mode.Normal);
        play.Say(play.Texts[words, _name]);
        _camera.Leave();
        Input.MouseMode = Input.MouseModeEnum.Visible;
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

    private void See(Puppet puppet)
    {
        var front = _camera.Front;
        Hand = _work!.Look(puppet.Exact, new(front.X, front.Y));
        Progress = _work.Progress();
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
        if (_puppet is not { } puppet || _rest > 0 || puppet.IsWaiting || play.Clock.IsPaused || Progress is not null)
        {
            return;
        }
        See(puppet);
        if (Pick >= 0)
        {
            puppet.Do(Hand.Choices[Pick].Act);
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

    // The camera stays over the ground and out of the houses.
    private bool IsFree(Vector3 eyes, Vector3 place) =>
        place.Y > land.SurfaceAt(place.X, place.Z) + CameraToGround
        && !(HouseAt(place.X, place.Z) is { } house && place.Y < house.View.Position.Y + (house.View.Model.Height * 0.95f));

    private (int Id, BuildingView View)? HouseAt(float x, float z)
    {
        var cell = new Cell(Mathf.FloorToInt(x / 2), Mathf.FloorToInt(z / 2));
        foreach (var (id, view) in play.City.Views)
        {
            if (view.IsReady && view.Building.Covers(cell))
            {
                return (id, view);
            }
        }
        return null;
    }
}
