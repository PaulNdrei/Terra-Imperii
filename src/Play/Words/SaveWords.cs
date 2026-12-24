using System.Globalization;
using Terra.Sim.Saves;

namespace Terra.Play.Words;

/// <summary>The words of a save in the list.</summary>
public static class SaveWords
{
    public static string Played(long seconds)
    {
        var minutes = Math.Max(1, seconds / 60);
        return minutes < 60 ? $"{minutes} min" : $"{minutes / 60} h {minutes % 60} min";
    }

    public static string When(SaveHeader header) =>
        DateTimeOffset.FromUnixTimeSeconds(header.SavedAt).ToLocalTime().ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture);

    public static string About(Texts texts, SaveHeader header) =>
        texts["saves.about", header.People, Played(header.Played)];

    /// <summary>
    /// The land and the people, such as "Latium · Rome". A save from before the choices has none, and a name from another
    /// version of the game stays out.
    /// </summary>
    public static string Game(Texts texts, SaveHeader header) => string.Join(" · ", ((string[])
    [
        header.Land.Length > 0 && header.Land.All(char.IsAsciiDigit) ? texts["saves.land", header.Land] : Known(texts, $"place.{header.Land}"),
        Known(texts, $"civilization.{header.Civilization}"),
    ]).Where(text => text.Length > 0));

    private static string Known(Texts texts, string key) => texts.Has(key) ? texts[key] : "";

    public static string Problem(Texts texts, SaveProblem problem) => texts[$"saves.{problem}"];
}
