using Godot;

namespace Terra.Game.World;

/// <summary>The way of the sun and the moon. East is +x and south is +z, so the sun goes down over the sea in the west.</summary>
internal static class SkyPath
{
    public const float Sunrise = 5.5f;
    public const float Sunset = 19.8f;

    // The moon goes down in the west near the end of the night, so the evening always has moonlight.
    private const float Moonrise = 14f;
    private const float Moonset = 29.4f;

    /// <summary>The direction from the ground to the sun. In winter the sun stays lower.</summary>
    public static Vector3 Sun(float hour, float winter) => Arc((hour - Sunrise) / (Sunset - Sunrise), Mathf.Lerp(50, 34, winter));

    public static Vector3 Moon(float hour) => Arc(((hour < 12 ? hour + 24 : hour) - Moonrise) / (Moonset - Moonrise), 44);

    /// <summary>A light that is too flat makes endless shadows, so it stays a little higher than the thing in the sky.</summary>
    public static Vector3 Lifted(Vector3 way, float lowest)
    {
        var flat = new Vector2(way.X, way.Z).Normalized();
        var rise = Mathf.Max(Mathf.Asin(way.Y), Mathf.DegToRad(lowest));
        return new(flat.X * Mathf.Cos(rise), Mathf.Sin(rise), flat.Y * Mathf.Cos(rise));
    }

    // Part 0 is the rise and part 1 is the set. Before and after them, it is under the ground.
    private static Vector3 Arc(float part, float highest)
    {
        // A small power keeps the sun low for longer: the golden hour.
        var wave = Mathf.Sin(Mathf.Clamp(part, -0.3f, 1.3f) * Mathf.Pi);
        var rise = Mathf.DegToRad(highest) * Mathf.Sign(wave) * Mathf.Pow(Mathf.Abs(wave), 0.95f);
        var turn = Mathf.DegToRad(Mathf.Lerp(-12, 192, Mathf.Clamp(part, -0.3f, 1.3f)));
        return new(Mathf.Cos(turn) * Mathf.Cos(rise), Mathf.Sin(rise), Mathf.Sin(turn) * Mathf.Cos(rise));
    }
}
