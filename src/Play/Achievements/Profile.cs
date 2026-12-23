using System.Collections.Immutable;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using Terra.Sim.Achievements;

namespace Terra.Play.Achievements;

/// <summary>The first time that the player got an achievement, in any city.</summary>
/// <param name="Name">
/// The name of an <see cref="Achievement"/>, or "Won." and the name of a <see cref="Branch"/>. It is a text, so an older
/// game keeps the achievements of a newer one.
/// </param>
/// <param name="At">The seconds since 1970, in UTC.</param>
/// <param name="City">The name of the city.</param>
public sealed record FirstTime(string Name, long At, string City)
{
    /// <summary>What a newer game wrote here.</summary>
    [JsonExtensionData]
    public IDictionary<string, JsonElement>? More { get; init; }
}

/// <summary>
/// What the player got in all games. It never changes: <see cref="With"/> gives a new one. It has nothing about the
/// computer or the name of the player, and nothing goes to the internet.
/// </summary>
public sealed class Profile
{
    public const int LargestFile = 1_000_000;
    private const int MostItems = 1_000;
    private const int LongestText = 100;
    private const string OfWin = "Won.";
    private const long Latest = 100_000_000_000;

    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,

        // The file is no part of a web page, so a letter stays a letter.
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    // The format of the file. A newer game can only add fields, so each game reads each file.
    private sealed record Written(int Format, FirstTime[] Achievements)
    {
        [JsonExtensionData]
        public IDictionary<string, JsonElement>? More { get; init; }
    }

    private readonly ImmutableSortedDictionary<string, FirstTime> _all;
    private readonly Written _head;

    private Profile(ImmutableSortedDictionary<string, FirstTime> all, Written head) => (_all, _head) = (all, head);

    public static Profile Empty { get; } = new(ImmutableSortedDictionary.Create<string, FirstTime>(StringComparer.Ordinal), new(1, []));

    /// <summary>The number of achievements. A win is no achievement of its own.</summary>
    public int Count => _all.Keys.Count(name => !name.StartsWith(OfWin, StringComparison.Ordinal));

    /// <summary>The first time, or null.</summary>
    public FirstTime? Of(Achievement achievement) => _all.GetValueOrDefault($"{achievement}");

    /// <summary>
    /// The player won with this branch in one city, or got all its achievements in many. A later version can add an
    /// achievement to the branch, and the win stays.
    /// </summary>
    public bool Has(Branch branch) => _all.ContainsKey($"{OfWin}{branch}") || AchievementKinds.Of(branch).All(kind => Of(kind.Achievement) is not null);

    /// <summary>What a city of this moment has.</summary>
    public static Profile Of(IEnumerable<Achievement> achievements, long at, string city, params IEnumerable<Branch> wins) =>
        new(
            Empty._all.AddRange(achievements.Select(achievement => $"{achievement}").Concat(wins.Select(branch => $"{OfWin}{branch}"))
                .Select(name => KeyValuePair.Create(name, new FirstTime(name, at, city)))),
            Empty._head);

    /// <summary>Both together. Nothing goes away, and the first time of each achievement stays.</summary>
    public Profile With(Profile other)
    {
        var all = _all;
        foreach (var (name, time) in other._all)
        {
            all = all.TryGetValue(name, out var known) && known.At <= time.At ? all : all.SetItem(name, time);
        }
        var more = (other._head.More ?? ImmutableDictionary<string, JsonElement>.Empty).Concat(_head.More ?? ImmutableDictionary<string, JsonElement>.Empty)
            .GroupBy(item => item.Key).ToDictionary(group => group.Key, group => group.Last().Value);
        return new(all, new(Math.Max(_head.Format, other._head.Format), []) { More = more.Count > 0 ? more : null });
    }

    public byte[] Write() => JsonSerializer.SerializeToUtf8Bytes(_head with { Achievements = [.. _all.Values] }, Options);

    /// <summary>The profile of a file. A file can come from another person, so a strange one is an <see cref="InvalidDataException"/>.</summary>
    public static Profile Read(byte[] file)
    {
        try
        {
            var read = file.Length <= LargestFile ? JsonSerializer.Deserialize<Written>(file, Options) : null;
            if (read is not { Format: > 0, Achievements: { Length: <= MostItems } items } || !items.All(IsGood))
            {
                throw new InvalidDataException("It is not a profile.");
            }
            var all = items.GroupBy(item => item.Name).Select(group => group.MinBy(item => item.At)!);
            return new(Empty._all.AddRange(all.Select(item => KeyValuePair.Create(item.Name, item))), read with { Achievements = [] });
        }
        catch (Exception error) when (error is JsonException or NotSupportedException)
        {
            throw new InvalidDataException("It is not a profile.", error);
        }
    }

    private static bool IsGood(FirstTime? item) =>
        item is { Name.Length: > 0 and <= LongestText, City.Length: <= LongestText, At: >= 0 and <= Latest };
}
