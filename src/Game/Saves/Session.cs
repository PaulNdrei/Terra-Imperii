using System.Globalization;
using Godot;
using Terra.Game.Net;
using Terra.Game.Play;
using Terra.Game.Shell;
using Terra.Play.Benchmark;
using Terra.Play.Saves;
using Terra.Sim.Orders;
using Terra.Sim.Saves;
using Terra.Sim.Terrain;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Saves;

/// <summary>What the scene shows: one city to play, or a city behind the start menu.</summary>
/// <param name="World">The state of the rules.</param>
/// <param name="Header">What the save knew about the player, or an empty one for a new city.</param>
/// <param name="IsMenu">The player does not play this city. Nothing of it is saved.</param>
/// <param name="File">The file that has exactly this city, or null for a city that is not on the disk.</param>
/// <param name="IsTrip">The camera trip of the benchmark goes through it.</param>
/// <param name="Turns">The other players of a shared city, or null.</param>
public sealed record Start(SimWorld World, SaveHeader Header, bool IsMenu = false, FileMark? File = null, bool IsTrip = false, ITurns? Turns = null);

/// <summary>
/// Goes from one game to another one. Each game is a new scene, so nothing of the old city can stay. `--menu=1` shows
/// the start menu together with other options, and `--saves=folder` uses another folder for the saves.
/// </summary>
internal static class Session
{
    /// <summary>The map of the first start. It is a beautiful one.</summary>
    public const ulong FirstMap = 12;

    private static Start? _next;

    /// <summary>The scene goes away because another city comes, and not because the game closes.</summary>
    public static bool IsChanging => _next is not null;

    public static SaveFolder Folder { get; } = new(Arguments.Value("saves") ?? (Arguments.Value("robot") is null ? Path.Combine(OS.GetUserDataDir(), "saves") : RobotFolder()));

    /// <summary>
    /// A game for a picture, a measure or a robot has options. It starts at once, and it saves nothing by itself, so it never
    /// touches the saves of a real player.
    /// </summary>
    public static bool IsForPlayer { get; } =
        Settings.IsOfPlayer || Arguments.Value("menu") is not null;

    /// <summary>The city that waits while the speed test runs. Null goes back to the start menu.</summary>
    public static Start? Waiting { get; set; }

    /// <summary>The speed test is over: the city that waits comes back.</summary>
    public static Start? TakeWaiting()
    {
        var city = Waiting;
        Waiting = null;
        return city;
    }

    /// <summary>The game of the scene that begins now.</summary>
    public static Start Take()
    {
        var start = _next;
        _next = null;
        return start ?? (Arguments.Value("benchmark") is not null ? ForTrip() : IsForPlayer ? Menu() : ForOptions());
    }

    // A picture or a measure can ask for a land with one city.
    private static bool HasNeighbor => Arguments.Value("neighbor") != "0";

    public static Start New(ulong map) => New(NewGame.Create(map, [], HasNeighbor));

    /// <summary>A new city on a real part of the Earth, such as "latium".</summary>
    public static Start New(string place) => New(NewGame.Create(place, [], HasNeighbor));

    private static Start New(SimWorld world) => new(world, new SaveHeader { City = Random.Shared.NextInt64(1, long.MaxValue), Speed = 1 });

    /// <summary>The town of the benchmark. It is the same each time.</summary>
    public static Start ForTrip()
    {
        var world = NewGame.Create(Trip.Map, []);
        Demo.Prepare(world, "town", Trip.People, Trip.SecondsBefore);
        return new(world, new SaveHeader { Speed = 1 }, true, IsTrip: true);
    }

    /// <summary>The city of a file. A bad file throws a <see cref="SaveException"/>.</summary>
    public static Start Open(string file)
    {
        var (header, world, mark) = Folder.Load(file, []);
        return new(world, header, File: mark);
    }

    /// <summary>Moves a save to the bin of the computer, so a mistake is not the end. It is false when that fails.</summary>
    public static bool Delete(string file)
    {
        if (Arguments.Value("robot") is null)
        {
            return OS.MoveToTrash(file) == Error.Ok;
        }
        File.Delete(file);
        return true;
    }

    /// <summary>Changes the scene. Without a game, it goes to the start menu.</summary>
    public static void Go(SceneTree tree, Start? next)
    {
        if (Closing.HasBegun)
        {
            return;
        }
        _next = next ?? Menu();
        Together.KeepOnly(_next.Turns);
        tree.ReloadCurrentScene();
    }

    // `--map=latium` opens a real place. `--seed=2` and the options of `Demo` make the city of a picture or a test.
    private static Start ForOptions()
    {
        var start = Arguments.Value("map") is { } map ? New(map) : New(Arguments.Value("seed") is { } seed ? ulong.Parse(seed, CultureInfo.InvariantCulture) : FirstMap);
        Demo.Prepare(start.World);
        start = Arguments.Value("shared") is null ? start : Together.Host(start);

        // The check of the motion needs a city with no player and with no tick of the rules, so that only its camera moves.
        return Arguments.Value("motion") is null ? start : start with { IsMenu = true, Header = start.Header with { Speed = 0 } };
    }

    // Each robot has its own folder. So it never sees the saves of the player, and two robots at the same time never
    // delete the saves of each other.
    private static string RobotFolder()
    {
        var all = Path.Combine(Path.GetTempPath(), "terra-robot-saves");
        var own = Path.Combine(all, System.Environment.ProcessId.ToString(CultureInfo.InvariantCulture));
        Directory.CreateDirectory(all);
        foreach (var old in Directory.GetDirectories(all))
        {
            if (old == own || Directory.GetCreationTimeUtc(old) < DateTime.UtcNow.AddDays(-1))
            {
                Directory.Delete(old, true);
            }
        }
        Directory.CreateDirectory(own);
        return Path.Combine(own, "saves");
    }

    // The last city of the player lives behind the menu.
    private static Start Menu() => Folder.OpenNewest([]) is { } save
        ? new(save.World, save.Header with { Speed = 1 }, true)
        : New(FirstMap) with { IsMenu = true };
}
