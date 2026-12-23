using Godot;

namespace Terra.Game.Shell;

/// <summary>Options after `--` on the command line, such as `--capture=picture.png`.</summary>
public static class Arguments
{
    /// <summary>`--panels=no` gives a picture of the world with nothing over it.</summary>
    public static bool HasPanels => Value("panels") != "no";

    public static string? Value(string name)
    {
        var start = $"--{name}=";
        return OS.GetCmdlineUserArgs().FirstOrDefault(text => text.StartsWith(start, StringComparison.Ordinal))?[start.Length..];
    }
}
