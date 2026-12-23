using Godot;

namespace Terra.Game.Shell;

/// <summary>The choices of the player that stay for the next start. All parts of the game share this one file.</summary>
internal static class Settings
{
    private const string File = "user://settings.cfg";
    private static readonly ConfigFile Values = Load();

    public static bool Is(string section, string key) => Values.GetValue(section, key, false).AsBool();

    public static string Text(string section, string key) => Values.GetValue(section, key, "").AsString();

    public static void Set(string section, string key, Variant value)
    {
        Values.SetValue(section, key, value);
        if (Arguments.Value("robot") is not null)
        {
            // A test must not change what the person of this computer chose.
            return;
        }
        if (Values.Save(File) is var error and not Error.Ok)
        {
            GD.PushWarning($"The settings were not saved: {error}");
        }
    }

    // The first start has no file. The settings are then empty.
    private static ConfigFile Load()
    {
        var values = new ConfigFile();
        values.Load(File);
        return values;
    }
}
