using System.Globalization;
using Godot;
using Terra.Game.Play;
using Terra.Game.Shell;
using Terra.Play.Benchmark;
using Terra.Play.Saves;
using Terra.Sim.Saves;
using Terra.Sim.Terrain;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Saves;

/// <summary>What the scene shows: one city to play, or a city behind the start menu.</summary>
/// <param name="World">The state of the rules.</param>
/// <param name="Header">What the save knew about the player, or an empty one for a new city.</param>
/// <param name="IsMenu">The player does not play this city. Nothing of it is saved.</param>
/// <param name="IsTrip">The camera trip of the benchmark goes through it.</param>
public sealed record Start(SimWorld World, SaveHeader Header, bool IsMenu = false, bool IsTrip = false);

/// <summary>
/// Goes from one game to another one. Each game is a new scene, so nothing of the old city can stay. `--menu=1` shows
/// the start menu together with other options, and `--saves=folder` uses another folder for the saves.
/// </summary>
internal static class Session
{
    /// <summary>The map of the first start. It is a beautiful one.</summary>
    public const ulong FirstMap = 12;

    private static Start? _next;

    public static SaveFolder Folder { get; } = new(Arguments.Value("saves") ?? (Arguments.Value("robot") is null ? Path.Combine(OS.GetUserDataDir(), "saves") : RobotFolder()));

    /// <summary>
    /// A game for a picture, a measure or a robot has options. It starts at once, and it saves nothing by itself, so it never
    /// touches the saves of a real player.
    /// </summary>
    public static bool IsForPlayer { get; } =
        OS.GetCmdlineUserArgs().All(text => text.StartsWith("--language=", StringComparison.Ordinal) || text.StartsWith("--saves=", StringComparison.Ordinal))
        || Arguments.Value("menu") is not null;

    /// <summary>The game of the scene that begins now.</summary>
    public static Start Take()
    {
        var start = _next;
        _next = null;
        return start ?? (Arguments.Value("benchmark") is not null ? ForTrip() : IsForPlayer ? Menu() : ForOptions());
    }

    public static Start New(ulong map) => new(NewGame.Create(map, []), new SaveHeader { City = Random.Shared.NextInt64(1, long.MaxValue), Speed = 1 });

    /// <summary>The town of the benchmark. It is the same each time.</summary>
    public static Start ForTrip()
    {
        var world = NewGame.Create(Trip.Map, []);
        Demo.Prepare(world, "town", Trip.People, Trip.SecondsBefore);
        return new(world, new SaveHeader { Speed = 1 }, true, true);
    }

    /// <summary>The city of a file. A bad file throws a <see cref="SaveException"/>.</summary>
    public static Start Open(string file)
    {
        var (header, world) = SaveFolder.Open(file, []);
        return new(world, header);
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
        _next = next ?? Menu();
        tree.ReloadCurrentScene();
    }

    // `--seed=2` and the options of `Demo` make the city of a picture or a test.
    private static Start ForOptions()
    {
        var start = New(Arguments.Value("seed") is { } seed ? ulong.Parse(seed, CultureInfo.InvariantCulture) : FirstMap);
        Demo.Prepare(start.World);
        return start;
    }

    // A robot never sees the saves of the player, nor the ones of the last robot.
    private static string RobotFolder()
    {
        var folder = Path.Combine(OS.GetUserDataDir(), "robot-saves");
        if (Directory.Exists(folder))
        {
            Directory.Delete(folder, true);
        }
        return folder;
    }

    // The last city of the player lives behind the menu.
    private static Start Menu()
    {
        foreach (var save in Folder.List().Where(save => save.Problem is null))
        {
            try
            {
                return Open(save.Path) with { IsMenu = true };
            }
            catch (SaveException error)
            {
                GD.PushWarning($"{save.Path}: {error}");
            }
        }
        return New(FirstMap) with { IsMenu = true };
    }
}
