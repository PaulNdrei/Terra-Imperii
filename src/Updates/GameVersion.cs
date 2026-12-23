namespace Terra.Updates;

/// <summary>A version such as 1.4.0. The tag form v1.4.0 is also valid.</summary>
public static class GameVersion
{
    public static Version Parse(string text) =>
        TryParse(text, out var version) ? version : throw new FormatException($"\"{text}\" is not a version.");

    public static bool TryParse(string text, out Version version)
    {
        version = new Version(0, 0, 0);
        var plain = text.StartsWith('v') ? text[1..] : text;
        if (plain.Count(letter => letter == '.') != 2 || !Version.TryParse(plain, out var parsed))
        {
            return false;
        }
        version = parsed;
        return true;
    }
}
