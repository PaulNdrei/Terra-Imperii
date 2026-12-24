using System.Numerics;

namespace Terra.Play.Maps.Drawing;

/// <summary>
/// The band around a map: a small form that repeats. In the form, 0 to 1 goes along the band, and 0 to 1 goes from its outer
/// edge to the map.
/// </summary>
internal sealed record MapBorder
{
    /// <summary>The lines of the form.</summary>
    public IReadOnlyList<Vector2[]> Lines { get; init; } = [];

    /// <summary>The width of the lines, in units.</summary>
    public float Pen { get; init; } = 2.1f;

    /// <summary>The filled parts of the form.</summary>
    public IReadOnlyList<Vector2[]> Fills { get; init; } = [];

    /// <summary>The width of the ink around the filled parts, in units.</summary>
    public float Outline { get; init; }

    /// <summary>The filled form in each corner.</summary>
    public required Vector2[] Corner { get; init; }

    /// <summary>The length of one form, as a share of the width of the band.</summary>
    public required float Step { get; init; }

    /// <summary>The color of the band, and how much of the paper it covers.</summary>
    public required Vector3 Ground { get; init; }

    public required float Cover { get; init; }

    /// <summary>The color of the form.</summary>
    public required Vector3 Drawn { get; init; }

    /// <summary>The meander of Greece and Rome.</summary>
    public static MapBorder Meander { get; } = new()
    {
        Lines = [[new(0, 0.81f), new(0, 0.19f), new(0.78f, 0.19f), new(0.78f, 0.64f), new(0.36f, 0.64f), new(0.36f, 0.44f)], [new(0, 0.81f), new(1, 0.81f)]],
        Corner = [new(0.25f, 0.25f), new(0.75f, 0.25f), new(0.75f, 0.75f), new(0.25f, 0.75f)],
        Step = 0.88f,
        Ground = MapLook.Color("a94634"),
        Cover = 0.92f,
        Drawn = MapLook.Color("f0dcae"),
    };

    /// <summary>A wave that runs along the band.</summary>
    public static MapBorder Wave { get; } = new()
    {
        Fills =
        [
            [
                .. Soft(new(0, 0.78f), new(0.22f, 0.68f), new(0.42f, 0.32f), new(0.66f, 0.14f), new(0.88f, 0.25f), new(0.9f, 0.46f), new(0.76f, 0.54f), new(0.66f, 0.44f)),
                .. Soft(new(0.66f, 0.44f), new(0.72f, 0.65f), new(1, 0.78f)),
            ],
        ],
        Outline = 1.1f,
        Corner = Terra.Play.Maps.Drawing.Lines.Circle(new(0.45f, 0.45f), 0.24f, 20),
        Step = 1.3f,
        Ground = MapLook.Color("a8432a"),
        Cover = 0.3f,
        Drawn = MapLook.Color("a8432a"),
    };

    /// <summary>Dark and light bars, as on the scale of a map maker.</summary>
    public static MapBorder Scale { get; } = new()
    {
        Fills = [[new(0, 0.2f), new(0.5f, 0.2f), new(0.5f, 0.62f), new(0, 0.62f)]],
        Lines = [[new(0, 0.2f), new(1, 0.2f)], [new(0, 0.62f), new(1, 0.62f)]],
        Pen = 1.2f,
        Corner = [new(0.2f, 0.2f), new(1, 0.2f), new(1, 0.62f), new(0.62f, 0.62f), new(0.62f, 1), new(0.2f, 1)],
        Step = 3.4f,
        Ground = MapLook.Color("eedfc0"),
        Cover = 0,
        Drawn = MapLook.Color("6b4630"),
    };

    private static List<Vector2> Soft(params ReadOnlySpan<Vector2> knots) => Terra.Play.Maps.Drawing.Lines.Soft(knots);
}
