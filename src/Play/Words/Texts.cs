using System.Globalization;
using System.Text.Json;
using Terra.Sim.Civilizations;

namespace Terra.Play.Words;

/// <summary>All the words of the screen in one language. Each language is one file beside this one.</summary>
public sealed class Texts
{
    public static readonly IReadOnlyList<string> Languages = ["es", "en"];

    private readonly Dictionary<string, string> _of;
    private readonly string _end;

    private Texts(string language, Dictionary<string, string> of, Civilization civilization) =>
        (Language, _of, _end) = (language, of, $"@{civilization}");

    public string Language { get; }

    public IEnumerable<string> Keys => _of.Keys;

    public string this[string key] => Find(key) ?? key;

    /// <summary>The words with values in the places {0}, {1} and so on. With the value 1, a key with the end `.one` wins.</summary>
    public string this[string key, params object[] values]
    {
        get
        {
            var one = $"{key}.one";
            var text = (values is [1, ..] ? Find(one) : null) ?? this[key];
            return string.Format(CultureInfo.InvariantCulture, text, values);
        }
    }

    /// <summary>
    /// The same words in a city of this civilization. A key can have another text there: `building.Hut@Egypt` wins over
    /// `building.Hut` in an Egyptian city.
    /// </summary>
    public Texts In(Civilization civilization) => new(Language, _of, civilization);

    public bool Has(string key) => _of.ContainsKey(key);

    /// <summary>The language of a computer, such as "es_ES". Every language that we do not have becomes English.</summary>
    public static string Choose(string locale)
    {
        var start = locale.Split('_', '-', '.')[0];
        return Languages.FirstOrDefault(language => string.Equals(language, start, StringComparison.OrdinalIgnoreCase)) ?? "en";
    }

    public static Texts Load(string language)
    {
        using var file = typeof(Texts).Assembly.GetManifestResourceStream($"{language}.json")
            ?? throw new ArgumentException($"There are no texts in {language}.", nameof(language));
        return new(language, JsonSerializer.Deserialize<Dictionary<string, string>>(file)!, Civilization.Rome);
    }

    private string? Find(string key) => _of.GetValueOrDefault(key + _end) ?? _of.GetValueOrDefault(key);
}
