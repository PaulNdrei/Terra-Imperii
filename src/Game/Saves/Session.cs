using System.Globalization;
using Godot;
using Terra.Game.Shell;
using Terra.Play.Saves;
using Terra.Sim.Saves;
using Terra.Sim.Terrain;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Saves;

/// <summary>What the scene shows: one city to play, or a city behind the start menu.</summary>
/// <param name="World">The state of the rules.</param>
/// <param name="Header">What the save knew about the player, or an empty one for a new city.</param>
/// <param name="IsMenu">The city only lives behind the menu. Nothing of it is saved.</param>
/// <param name="File">The file that has exactly this city, or null for a city that is not on the disk.</param>
public sealed record Start(SimWorld World, SaveHeader Header, bool IsMenu = false, string? File = null);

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
        OS.GetCmdlineUserArgs().All(text => text.StartsWith("--language=", StringComparison.Ordinal) || text.StartsWith("--saves=", StringComparison.Ordinal))
        || Arguments.Value("menu") is not null;

    /// <summary>The game of the scene that begins now.</summary>
    public static Start Take()
    {
        var start = _next;
        _next = null;
        return start ?? (IsForPlayer ? Menu() : New(
            Arguments.Value("seed") is { } seed ? ulong.Parse(seed, CultureInfo.InvariantCulture) : FirstMap));
    }

    public static Start New(ulong map) => new(NewGame.Create(map, []), new SaveHeader { City = Random.Shared.NextInt64(1, long.MaxValue), Speed = 1 });

    /// <summary>The city of a file. A bad file throws a <see cref="SaveException"/>.</summary>
    public static Start Open(string file)
    {
        var (header, world) = SaveFolder.Open(file, []);
        return new(world, header, File: file);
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

    // A robot never sees the saves of the player, nor the ones of the last robot.
    private static string RobotFolder()
    {
        var folder = Path.Combine(OS.GetUserDataDir(), "robot-saves");
        foreach (var file in ((string[])[folder, $"{folder}-copy{SaveFolder.Extension}"]).Where(File.Exists))
        {
            File.Delete(file);
        }
        foreach (var old in (string[])[folder, $"{folder}-away"])
        {
            if (Directory.Exists(old))
            {
                Directory.Delete(old, true);
            }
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
