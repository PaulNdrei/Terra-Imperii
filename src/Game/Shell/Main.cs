using System.Globalization;
using Godot;
using Terra.Game.Audio;
using Terra.Game.Benchmark;
using Terra.Game.Camera;
using Terra.Game.Lamps;
using Terra.Game.Land;
using Terra.Game.Life;
using Terra.Game.Motion;
using Terra.Game.People;
using Terra.Game.Play;
using Terra.Game.Saves;
using Terra.Game.Updates;
using Terra.Game.World;
using Terra.Sim.Terrain;
using SimLand = Terra.Sim.Terrain.Land;
using Tree = Terra.Sim.Terrain.Tree;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Shell;

/// <summary>
/// The first scene. It builds the world, the camera and the screen parts. `--seed=2` chooses another land, and
/// `--view=x,z,zoom,turn,tilt` another first view. `--look=` is the same, but x and z begin at the first village.
/// `--people=1000` adds people with no rules, and `--neighbor=0` leaves out the second city.
/// `--neighbor=egypt` gives it another civilization.
/// </summary>
public sealed partial class Main : Node3D
{
    private readonly StartTimes _times = new();
    private readonly Start _start;
    private GameView? _game;

    public Main()
    {
        _times.End("engine");
        _start = Session.Take();
        CityLook.Begin(_start.World);
        _times.End("rules");
    }

    private SimWorld World => _start.World;

    public override void _Ready()
    {
        if (MapPictures.Run(GetTree()))
        {
            return;
        }
        var capture = Arguments.Value("capture");
        var measure = Arguments.Value("measure");
        var hud = new Hud { Visible = !_start.IsTrip };
        AddChild(hud);
        if (capture is null && measure is null && Arguments.Value("motion") is null)
        {
            // Before the world, because a thing of the world can sound from its first moment.
            AddChild(new GameAudio(CityLook.Kind.Music!, key => hud.Say(Language.Texts[key])));
        }
        AddChild(new Letters());
        AddChild(new Picture((key, quality) => hud.Say(Language.Texts[key, Language.Texts[$"quality.{quality}"]])));
        var dayLight = new DayLight(new WorldClock(() => _game?.Ticks ?? World.Now));
        AddChild(dayLight);
        var land = new LandView(World) { Winter = () => dayLight.Winter };
        AddChild(land);
        _times.End("land");
        var start = World.All<SimLand>()[0].Component.Start;
        var lamps = new LampLight(dayLight, land.MapSize);
        AddChild(lamps);
        var life = new WildLife(land, dayLight, _start.IsTrip ? 7 : null);
        AddChild(life);
        AddChild(new Soundscape(World, land, dayLight));
        AddChild(new Moments.Moments());
        var flight = Arguments.Value("fly") is { } fly ? Flight.Parse(fly) : null;
        var look = Arguments.Value("look") is { } text ? CameraView.Parse(text) : (CameraView?)null;
        var camera = new StrategyCamera(
            land,
            look is { } near ? near with { X = near.X + (start.X / 1000f), Z = near.Z + (start.Z / 1000f) }
            : flight?[0] ?? (Arguments.Value("view") is { } view ? CameraView.Parse(view) : CameraView.Saved(_start.Header.View, land.MapSize) ?? FirstView.Of(land, start.X / 1000f, start.Z / 1000f)));
        AddChild(camera);
        AddChild(_game = new GameView(_start, land, camera, lamps, life));
        _times.End("city");
        _times.PrintAfterFirstPicture(GetTree());
        if (_start.IsTrip)
        {
            AddChild(new TripRun(camera, _game, new(start.X / 1000f, start.Z / 1000f)));
        }
        else if (_start.IsMenu && Arguments.Value("motion") is null)
        {
            AddChild(new StartMenu(camera));
        }

        // The city must be on the disk before the window goes away.
        GetTree().AutoAcceptQuit = false;
        if (Arguments.Value("clear-plants") is { } place)
        {
            // `--clear-plants=x,z,width,depth` shows the ground that a building will have.
            var parts = place.Split(',').Select(part => float.Parse(part, CultureInfo.InvariantCulture)).ToArray();
            var (x, z, width, depth) = (parts[0], parts[1], parts[2], parts[3]);
            land.ClearPlants(new(x, z), new(x + width, z), new(x + width, z + depth), new(x, z + depth));
        }
        if (Arguments.Value("people") is { } people)
        {
            var center = new Vector2(start.X / 1000f, start.Z / 1000f);
            AddChild(new PeopleDemo(land, center, int.Parse(people, CultureInfo.InvariantCulture), Arguments.Value("parade") is not null));
        }
        if (Arguments.Value("remove-trees") is { } count)
        {
            _ = RemoveTrees(int.Parse(count, CultureInfo.InvariantCulture));
        }
        if (Arguments.Value("motion") is { } trip)
        {
            MotionCheck.StandStill(this, life);
            AddChild(new MotionCheck(land, camera, _game, new(start.X / 1000f, start.Z / 1000f), trip, Arguments.Value("motion-folder") ?? "."));
            return;
        }
        if (capture is { } file)
        {
            AddChild(new Capture(file));
            return;
        }
        if (measure is { } seconds)
        {
            AddChild(new Measure(double.Parse(seconds, CultureInfo.InvariantCulture)));
            return;
        }
        if (flight is not null)
        {
            AddChild(new Flight(camera, flight, double.Parse(Arguments.Value("seconds") ?? "20", CultureInfo.InvariantCulture)));
            return;
        }
        AddChild(new UpdateChecker());
    }

    public override void _Notification(int what)
    {
        if (what == NotificationWMCloseRequest)
        {
            _game?.Quit();
        }
    }

    // Godot 4.7 can wait for ever while it closes, when materials still wait for their background work: a worker goes to
    // sleep and nothing wakes it. This empty task is the last of that queue. When it is done, the queue is empty.
    public override void _ExitTree() =>
        WorkerThreadPool.WaitForTaskCompletion(WorkerThreadPool.AddTask(Callable.From(() => { })));

    // `--remove-trees=200` cuts the nearest trees after the first frame, to test that the screen follows the rules.
    private async Task RemoveTrees(int count)
    {
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        var start = World.All<SimLand>()[0].Component.Start;
        long Distance(Terra.Sim.Core.Entity entity)
        {
            var place = World.Get<Terra.Sim.Core.Position>(entity);
            long east = place.X - start.X;
            long south = place.Z - start.Z;
            return (east * east) + (south * south);
        }
        foreach (var (entity, _) in World.All<Tree>().OrderBy(tree => Distance(tree.Entity)).Take(count).ToList())
        {
            World.Destroy(entity);
        }
    }
}
