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

    public static string Problem(Texts texts, SaveProblem problem) => texts[$"saves.{problem}"];
}
