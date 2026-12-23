using System.Globalization;

namespace Terra.Play.Pictures;

/// <summary>How rich the picture is. One word sets all details together.</summary>
public enum Quality
{
    High,
    Medium,
    Low,
}

/// <summary>What the player chose on the page of the picture. The settings file keeps it.</summary>
/// <param name="Quality">How rich the picture is.</param>
/// <param name="IsFullScreen">The game covers the whole screen, with no frame and no bar.</param>
/// <param name="Limit">The most pictures in a second. 0 is no limit.</param>
public sealed record PictureChoice(Quality Quality = Quality.High, bool IsFullScreen = false, int Limit = 0)
{
    /// <summary>A lower number keeps a laptop cool and saves its battery.</summary>
    public static IReadOnlyList<int> Limits { get; } = [30, 60, 0];

    /// <summary>
    /// A picture, a robot and a measure must be the same on each computer. So a game with other options than these never
    /// reads the settings of the person.
    /// </summary>
    public static bool IsOfPlayer(IEnumerable<string> options) =>
        options.All(text => text.StartsWith("--language=", StringComparison.Ordinal) || text.StartsWith("--saves=", StringComparison.Ordinal));

    /// <summary>A value that is missing, broken or from another version gives its default.</summary>
    public static PictureChoice Read(Func<string, string> value) => new(
        QualityOf(value("quality")) ?? Quality.High,
        value("full_screen") == "on",
        int.TryParse(value("limit"), NumberStyles.None, CultureInfo.InvariantCulture, out var limit) && Limits.Contains(limit) ? limit : 0);

    public void Write(Action<string, string> set)
    {
        set("quality", Quality.ToString());
        set("full_screen", IsFullScreen ? "on" : "off");
        set("limit", Limit.ToString(CultureInfo.InvariantCulture));
    }

    /// <summary>The quality with this name, such as "low", or null.</summary>
    public static Quality? QualityOf(string? name)
    {
        foreach (var quality in Enum.GetValues<Quality>())
        {
            if (string.Equals(name, quality.ToString(), StringComparison.OrdinalIgnoreCase))
            {
                return quality;
            }
        }
        return null;
    }
}

/// <summary>What a quality changes. The high one is the picture that the artists made.</summary>
/// <param name="Pixels">The most pixels of the 3D picture. A larger screen gets a smaller picture that is made larger.</param>
/// <param name="Smooth">The samples for smooth edges. 1 is none.</param>
/// <param name="ShadowMap">The size of the picture of the shadows, on each side.</param>
/// <param name="ShadowReach">The part of the usual distance that has shadows.</param>
/// <param name="HasSoftCorners">The soft dark in corners and below roofs.</param>
/// <param name="PlantReach">The part of the usual distance where plants are visible.</param>
/// <param name="Grass">The part of the short grass near the camera.</param>
public sealed record Details(int Pixels, int Smooth, int ShadowMap, float ShadowReach, bool HasSoftCorners, float PlantReach, float Grass)
{
    private static readonly Details High = new(3_000_000, 2, 4096, 1, true, 1, 1);
    private static readonly Details Medium = new(2_000_000, 2, 4096, 0.8f, true, 0.8f, 0.6f);
    private static readonly Details Low = new(1_200_000, 2, 2048, 0.6f, false, 0.6f, 0.3f);

    public static Details Of(Quality quality) => quality switch
    {
        Quality.Low => Low,
        Quality.Medium => Medium,
        _ => High,
    };
}
