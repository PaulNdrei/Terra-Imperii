using Godot;

namespace Terra.Game.World;

/// <summary>
/// The strength of each season for a time of the year, from 0 to 1. `World/seasons.gdshaderinc` has the same curves,
/// so change both.
/// </summary>
public static class Seasons
{
    public static float Autumn(float year) => Mathf.SmoothStep(0.46f, 0.60f, year) * (1 - Mathf.SmoothStep(0.72f, 0.84f, year));

    public static float Winter(float year) => Mathf.SmoothStep(0.73f, 0.85f, year) * (1 - Mathf.SmoothStep(0.92f, 1, year));

    /// <summary>The gold of the leaves that fall. They keep it until the last one is gone.</summary>
    public static float Gilded(float year) => year < 0.88f ? Mathf.SmoothStep(0.46f, 0.60f, year) : 0;

    /// <summary>The time of the flowers and of the small insects.</summary>
    public static float Bloom(float year) => (1 - Mathf.SmoothStep(0.42f, 0.56f, year)) + Mathf.SmoothStep(0.96f, 1, year);
}
