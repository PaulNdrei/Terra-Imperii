using Godot;
using Terra.Play.Pictures;

namespace Terra.Game.Shell;

/// <summary>The choices of the player that stay for the next start. All parts of the game share this one file.</summary>
internal static class Settings
{
    /// <summary>
    /// The game runs for the player. A picture, a robot and a measure begin with the defaults, so they are the same on each
    /// computer, and they change nothing that the person of this computer chose.
    /// </summary>
    public static bool IsOfPlayer { get; } = PictureChoice.IsOfPlayer(OS.GetCmdlineUserArgs());

    // `--settings=file.cfg` gives a test its own file.
    private static readonly string? File = Arguments.Value("settings") ?? (IsOfPlayer ? "user://settings.cfg" : null);
    private static readonly ConfigFile Values = Load();

    /// <summary>A choice stays for the next start.</summary>
    public static bool HasFile => File is not null;

    public static bool Is(string section, string key) => Values.GetValue(section, key, false).AsBool();

    public static string Text(string section, string key) => Values.GetValue(section, key, "").AsString();

    public static void Set(string section, string key, Variant value)
    {
        Values.SetValue(section, key, value);
        Save();
    }

    /// <summary>Many choices, and the disk writes one time.</summary>
    public static void Set(string section, Action<Action<string, string>> write)
    {
        write((key, value) => Values.SetValue(section, key, value));
        Save();
    }

    private static void Save()
    {
        if (File is not null && Values.Save(File) is var error and not Error.Ok)
        {
            GD.PushWarning($"The settings were not saved: {error}");
        }
    }

    // The first start has no file, and a broken file gives nothing. The settings are then empty.
    private static ConfigFile Load()
    {
        var values = new ConfigFile();
        if (File is not null)
        {
            values.Load(File);
        }
        return values;
    }
}
