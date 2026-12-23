using Godot;
using Terra.Game.Audio;
using Terra.Game.Buildings;
using Terra.Game.Camera;
using Terra.Game.Farms;
using Terra.Game.Goods;
using Terra.Game.Interface;
using Terra.Game.Lamps;
using Terra.Game.Land;
using Terra.Game.Life;
using Terra.Game.Moments;
using Terra.Game.People;
using Terra.Game.Shell;
using Terra.Play.Orders;
using Terra.Play.Time;
using Terra.Play.Words;
using Terra.Sim;
using Terra.Sim.Actions;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Orders;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Play;

/// <summary>
/// The living city: it runs the rules beside the picture, and draws the buildings, the fields, the goods and the
/// people. Add it after the land and the camera.
/// </summary>
public sealed partial class GameView(SimWorld world, LandView land, StrategyCamera camera, LampLight light, WildLife life) : Node3D
{
    // A video has a fixed time for each picture, so the rules must wait for the pictures.
    private readonly GameClock _clock = new(world, GameRules.Systems(), Engine.GetWriteMoviePath().Length == 0);

    private CityView _city = null!;
    private FarmsView _farms = null!;
    private RoadView _roads = null!;
    private GoodsView _goods = null!;
    private PeopleView _people = null!;
    private PlayState _play = null!;
    private DirectControl _direct = null!;
    private CityLamps _lamps = null!;
    private FinishedRoads _finished = null!;
    private Vector3 _firstPose;
    private Vector2 _firstTarget;
    private readonly Dictionary<int, Vector3> _underAxe = [];
    private int _lastRefusal;
    private bool _isBroken;
    private ulong _quietUntil;

    /// <summary>The tick of this picture, with its part. The sky moves with it.</summary>
    public double Ticks => _clock.Before.Now + ((_clock.Shown.Now - _clock.Before.Now) * (double)_clock.Blend);

    public override void _Ready()
    {
        var paints = new Paints(land);
        AddChild(_city = new CityView(world, land, paints));
        AddChild(_farms = new FarmsView(world, land, paints));
        AddChild(_roads = new RoadView(world, land, paints));
        AddChild(_goods = new GoodsView(world, land, _city, paints));

        var crowd = new Crowd();
        AddChild(crowd);
        if (PeopleDemo.CloudsOf(land) is { } clouds)
        {
            crowd.UseClouds(clouds);
        }
        _people = new PeopleView(_clock, land, _city, crowd);
        var chips = new Chips();
        AddChild(chips);
        _people.Struck += (blow, place) =>
        {
            Sounds.PlayAt(blow.Motion switch
            {
                Move.Chop => Sound.Axe,
                Move.DigStone => Sound.Pick,
                _ => Sound.Hammer,
            }, place);
            chips.Fly(blow.Motion, place, blow.Direction);
            _direct.Feel(blow.Person);
        };
        _city.Covered += land.ClearPlants;
        _farms.Covered += land.ClearPlants;
        _roads.Covered += land.ClearPlants;
        _city.Covered += life.LeaveTo;
        _farms.Covered += life.LeaveTo;
        _roads.Covered += life.LeaveTo;
        life.Watch(_people.Figures);
        land.TreeFell += place =>
        {
            Moments.Moments.Show(Moment.TreeFalls, place);
            life.Frighten(place);
        };
        (_lamps, _finished) = (new(world, _city, light), new(world, land));
        AddPlay(paints);
        Follow();
    }

    // The control and the panels. A panel comes after the controls, so it gets each click first.
    private void AddPlay(Paints paints)
    {
        _play = new PlayState(world, _clock, _city, camera, Language.Texts);
        AddChild(_direct = new DirectControl(_play, land, _people));
        _city.IsSelected = _play.Selection.Has;
        var placer = new Placer(_play, land, paints);
        var marks = new Marks(_play, land, _people);
        AddChild(placer);
        _play.Turned += turn => placer.Turn = turn;
        AddChild(marks);
        AddChild(new StoneGuide(_play, land));
        var pointer = new Pointer(world, land, _city, _people);
        var controls = new Controls(_play, pointer, placer, marks);
        AddChild(controls);
        AddChild(new Shortcuts(_play, placer, controls));
        AddChild(new PlayInterface(_play, controls, placer, _direct, paints, place => land.SurfaceAt(place.X, place.Y)));
        _play.Answered += (answer, _, _) =>
        {
            // One horn is enough when a player tries a few places.
            var now = Time.GetTicksMsec();
            if (answer == Answer.No && now > _quietUntil)
            {
                _quietUntil = now + 8_000;
                Sounds.Play(Sound.HornWarning);
            }
        };
        if (Arguments.Value("robot") is { } script)
        {
            AddChild(new Robot(script, _play, land, pointer, _direct, id => _people.Figures.Where(figure => figure.Id == id).Select(figure => (Vector3?)figure.Place).FirstOrDefault()));
        }
        if (Arguments.Value("lead") is { } view)
        {
            // `--lead=first` or `--lead=third` starts in the body of a person, for a picture or a measure.
            _direct.Start(world.All<Citizen>().First(item => Body.IsAdult(item.Component, world.Now)).Entity.Id, view == "first");
        }
        _firstPose = camera.Pose;
        _firstTarget = camera.Target;
    }

    public override void _Process(double delta)
    {
        if (_clock.Update(delta))
        {
            Follow();
            After();
        }
        if (_clock.Failure is { } failure && !_isBroken)
        {
            _isBroken = true;
            Report(failure);
        }
        _direct.Move(delta);
        _people.Show(delta);
        _direct.Look(delta);
        if (_play.Hints.Current == 0 && (camera.Pose.DistanceTo(_firstPose) > 0.25f || camera.Target.DistanceTo(_firstTarget) > 12))
        {
            _play.Hints.CameraMoved();
        }
    }

    public override void _ExitTree() => _clock.Dispose();

    // The rules stopped. The player gets one calm message, and we get a file that says why.
    private void Report(Exception failure)
    {
        const string name = "user://error.txt";
        GD.PushError($"The rules stopped: {failure}");
        using (var file = Godot.FileAccess.Open(name, Godot.FileAccess.ModeFlags.Write))
        {
            file?.StoreString($"Terra Imperii {Hud.Version}\n{Time.GetDatetimeStringFromSystem(true)} UTC, tick {world.Now}\n{failure}\n");
        }
        _play.Break(ProjectSettings.GlobalizePath(name));
    }

    // What the player must know after a tick: an order that the rules refused, and the first log.
    private void After()
    {
        _play.AfterTick();
        _direct.AfterTick();
        HearTrees();
        foreach (var (entity, refused) in world.All<RefusedOrder>())
        {
            if (entity.Id > _lastRefusal)
            {
                _lastRefusal = entity.Id;
                _play.Refused(refused);
            }
        }
        if (_play.Hints.Watch(world))
        {
            _play.Say(_play.Texts["hint.done"]);
            Sounds.Play(Sound.HornGoodNews);
        }
    }

    // A tree under an axe that is gone after the tick fell.
    private void HearTrees()
    {
        foreach (var (id, place) in _underAxe)
        {
            if (!world.Has<Terra.Sim.Terrain.Tree>(new(id)))
            {
                Sounds.PlayAt(Sound.FallingTree, place);
            }
        }
        _underAxe.Clear();
        foreach (var (_, doing) in world.All<Doing>())
        {
            if (doing.Act.Deed == Deed.Chop && world.TryGet<Position>(new(doing.Act.Target), out var at))
            {
                _underAxe[doing.Act.Target] = new(at.X / 1000f, land.HeightAt(at.X / 1000f, at.Z / 1000f), at.Z / 1000f);
            }
        }
    }

    private void Follow()
    {
        _city.Follow();
        _farms.Follow();
        _roads.Follow();
        _goods.Follow();
        _lamps.Follow();
        _finished.Follow();
    }
}
