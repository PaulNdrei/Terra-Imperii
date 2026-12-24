using System.Text.Json;
using Terra.Sim.Cities;

namespace Terra.Rivals;

/// <summary>How two versions did against each other, land by land.</summary>
/// <param name="Wins">The lands on which the first one did better over both games.</param>
/// <param name="Losses">The lands on which it did worse.</param>
/// <param name="Draws">The lands with nearly the same points.</param>
internal sealed record Score(int Wins, int Losses, int Draws)
{
    /// <summary>A smaller difference than this part of all points says nothing.</summary>
    private const double Nearly = 0.02;

    public int Lands => Wins + Losses + Draws;

    /// <summary>A win is 1 and a draw is a half.</summary>
    public double Points => Wins + (Draws / 2.0);

    /// <summary>The chance that two equally good versions give so many wins or more.</summary>
    public double Chance
    {
        get
        {
            var lands = Wins + Losses;
            // The logarithm of the chance of exactly so many losses. The plain number is too small for many lands.
            var (part, sum) = (-lands * Math.Log(2), 0.0);
            for (var losses = 0; losses <= Losses; losses++)
            {
                sum += Math.Exp(part);
                part += losses < lands ? Math.Log((double)(lands - losses) / (losses + 1)) : 0;
            }
            return Math.Min(1, sum);
        }
    }

    public bool IsBetter => Chance < 0.05;

    public static Score Of(IEnumerable<Game> games, string one)
    {
        var (wins, losses, draws) = (0, 0, 0);
        foreach (var land in games.GroupBy(game => game.Land))
        {
            var cities = land.SelectMany(game => game.Cities).ToArray();
            var (own, theirs) = (cities.Where(city => city.Mayor == one).Sum(city => city.Points), cities.Where(city => city.Mayor != one).Sum(city => city.Points));
            var apart = own - theirs;
            _ = Math.Abs(apart) <= Nearly * (own + theirs) ? draws++ : apart > 0 ? wins++ : losses++;
        }
        return new(wins, losses, draws);
    }
}

/// <summary>One line of <c>league.json</c>.</summary>
/// <param name="Lands">The lands that gave the number, over all older versions.</param>
internal sealed record Rank(string Name, int Strength, int Lands);

/// <summary>
/// The strength of each version. As in chess (Elo), 100 more mean 64 wins of 100 and 400 more mean 91. The oldest version
/// has 1000, and a number never changes later, so old and new results stay comparable.
/// </summary>
internal static class League
{
    public const int Start = 1_000;
    private static readonly JsonSerializerOptions Form = new() { WriteIndented = true, NewLine = "\n", PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    public static IReadOnlyList<Rank> Read(string file) => JsonSerializer.Deserialize<Rank[]>(File.ReadAllText(file), Form) ?? [];

    public static void Write(string file, IReadOnlyList<Rank> ranks) =>
        File.WriteAllText(file, JsonSerializer.Serialize(ranks, Form) + "\n");

    /// <summary>The versions before this one, from the table of the game.</summary>
    public static IReadOnlyList<Mayor> Older(Mayor mayor) => [.. Mayors.All.TakeWhile(other => other != mayor)];

    /// <summary>The strength that makes these results the most likely ones.</summary>
    public static int Strength(IReadOnlyList<(int Against, Score Score)> results)
    {
        var lands = results.Sum(result => result.Score.Lands);
        // Somebody who won everything is not endlessly strong: half a land is still open.
        var points = Math.Clamp(results.Sum(result => result.Score.Points), 0.5, Math.Max(0.5, lands - 0.5));
        var (low, high) = (results.Min(result => result.Against) - 1_000.0, results.Max(result => result.Against) + 1_000.0);
        for (var i = 0; i < 40; i++)
        {
            var middle = (low + high) / 2;
            var expected = results.Sum(result => result.Score.Lands / (1 + Math.Pow(10, (result.Against - middle) / 400)));
            (low, high) = expected < points ? (middle, high) : (low, middle);
        }
        return (int)Math.Round(low);
    }
}
