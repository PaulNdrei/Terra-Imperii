namespace Terra.Play.Pictures;

/// <summary>How large the letters are. The panels and the buttons grow with them, so nothing leaves its box.</summary>
public enum LetterSize
{
    Normal,
    Large,
    VeryLarge,
}

/// <summary>What a size means in a window.</summary>
public static class LetterSizes
{
    /// <summary>The interface is drawn for this window. A larger window makes it larger.</summary>
    public const float DrawnWidth = 1600;
    public const float DrawnHeight = 900;

    /// <summary>With less room than this, two panels would lie on each other in Spanish, which is the longest language.</summary>
    public const float LeastWidth = 1066;
    public const float LeastHeight = 600;

    /// <summary>A value that is missing or broken gives the normal size.</summary>
    public static LetterSize Read(string value) => Enum.GetValues<LetterSize>().FirstOrDefault(size => size.ToString() == value);

    public static float ScaleOf(LetterSize size) => size switch
    {
        LetterSize.Large => 1.2f,
        LetterSize.VeryLarge => 1.5f,
        _ => 1,
    };

    /// <summary>All panels have their room in a window of this size.</summary>
    public static bool Fits(LetterSize size, int width, int height)
    {
        // A part of a unit more or less changes nothing, and the division is not exact.
        var usual = Usual(width, height);
        return size == LetterSize.Normal || (width / usual / ScaleOf(size) > LeastWidth - 1 && height / usual / ScaleOf(size) > LeastHeight - 1);
    }

    /// <summary>The size of the player, or the largest one that this window has room for.</summary>
    public static LetterSize Shown(LetterSize wish, int width, int height) =>
        Enum.GetValues<LetterSize>().Last(size => size <= wish && Fits(size, width, height));

    /// <summary>How much larger the interface is than its drawing, in pixels of the screen.</summary>
    public static float Pixels(LetterSize wish, int width, int height) => Usual(width, height) * ScaleOf(Shown(wish, width, height));

    // In a small window, the interface does not shrink, because nobody could read it.
    private static float Usual(int width, int height) => MathF.Max(1, MathF.Min(width / DrawnWidth, height / DrawnHeight));
}
