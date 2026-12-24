namespace Terra.Play.Panels;

/// <summary>What a panel at the bottom takes of the screen, from its left to its right end and down from its top.</summary>
public readonly record struct PanelBox(float Left, float Right, float Top);

/// <summary>Where words over the world stand, so that no panel lies on them.</summary>
public static class WordPlace
{
    /// <summary>
    /// The left end of words that want to be in the middle of the screen, between two panels. Null says that the words are
    /// wider than the room there.
    /// </summary>
    public static float? Beside(float screen, float words, float left, float right) =>
        right - left < words ? null : Math.Clamp((screen - words) / 2, left, right - words);

    /// <summary>How much of the bottom of the screen lies under the words from `left` to `right`.</summary>
    public static float Below(float screen, float left, float right, IEnumerable<PanelBox> panels) =>
        panels.Where(panel => panel.Left < right && panel.Right > left).Select(panel => screen - panel.Top).DefaultIfEmpty(0).Max();
}
