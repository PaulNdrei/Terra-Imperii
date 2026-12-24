using System.Numerics;

namespace Terra.Play.Maps.Drawing;

/// <summary>Mountains and hills, drawn from the side. The light comes from the west.</summary>
internal static class HillForms
{
    private const int Points = 16;

    /// <summary>A mountain with a ridge that parts the light from the shade.</summary>
    /// <param name="hand">The work on the map.</param>
    /// <param name="foot">The middle of its foot.</param>
    /// <param name="size">Its width and its height in pixels.</param>
    /// <param name="tall">From 0 to 1. A tall one is sharp and has more lines.</param>
    /// <param name="seed">Its own form, from 0 to 1.</param>
    public static void Mountain(MapHand hand, Vector2 foot, Vector2 size, float tall, float seed)
    {
        var (sheet, look, unit) = (hand.Sheet, hand.Look, hand.Frame.Unit);
        var (top, sharp) = ((seed - 0.5f) * 0.22f, 1.15f + (0.75f * (1 - tall)));
        Vector2 At(float x)
        {
            var away = MathF.Abs(x - top) / (x < top ? 1 + top : 1 - top);
            var rough = (1 - away) * away * 0.42f * tall * SoftNoise.At((x * 3.1f) + (seed * 90), seed * 40, 71);
            return foot + (new Vector2(x / 2, -MathF.Max(0, 1 - MathF.Pow(away, sharp) + rough)) * size);
        }
        Vector2 From(Vector2 place, float x, float y) => place + (new Vector2(x, y) * size);
        List<Vector2> west = [.. Enumerable.Range(0, Points + 1).Select(i => At(float.Lerp(-1, top, i / (float)Points)))];
        List<Vector2> east = [.. Enumerable.Range(0, Points + 1).Select(i => At(float.Lerp(top, 1, i / (float)Points)))];
        var peak = east[0];

        // The foot fades into the land, so the mountain stands in it and not on it.
        float Up(Vector2 pixel, float part) => Math.Clamp((foot.Y + (size.Y * 0.1f) - pixel.Y) / (size.Y * part), 0, 1);
        sheet.Fill([.. west, .. east, From(foot, 0.3f, 0.1f), From(foot, -0.3f, 0.1f)], pixel =>
            (Vector3.Lerp(look.Paper, look.Slope, look.Paint * (0.35f + (0.65f * Up(pixel, 0.45f)))), MathF.Min(1, Up(pixel, 0.45f) * 1.6f)));
        const int bends = 5;
        List<Vector2> ridge = [peak];
        for (var i = 1; i <= bends; i++)
        {
            var down = i / (float)bends;
            ridge.Add(From(peak, (SoftNoise.At((i * 1.7f) + (seed * 50), seed * 30, 72) * 0.1f) + ((i % 2 == 0 ? -0.03f : 0.05f) * tall) + (0.1f * down), down * 0.86f));
        }
        sheet.Fill([.. east, From(foot, 0.36f, 0.04f), .. Enumerable.Reverse(ridge[1..])], pixel => (look.Shade, look.Paint * (0.25f + (0.65f * Up(pixel, 0.5f)))));

        var pen = hand.Frame.IsSmall ? 1.15f : 1.5f + (0.75f * tall);
        sheet.Ink(west, pen * 0.85f, look.Ink, 0.92f, 0.45f, 0.25f, share => 0.55f + (0.6f * share));
        sheet.Ink(east, pen * 1.45f, look.Ink, 0.95f, 0.45f, 0.25f, share => 1.25f - (0.6f * share));
        if (hand.Frame.IsSmall)
        {
            return;
        }
        sheet.Ink(ridge[..bends], pen * 0.7f, look.Ink, 0.8f, 0.4f, 0.3f, share => 1.1f - (0.7f * share));
        var strokes = (int)(3 + (7 * tall));
        for (var i = 1; i <= strokes; i++)
        {
            var outward = i / (strokes + 1f);
            var start = At(float.Lerp(top, 1, outward * 0.92f)) + (new Vector2(-1.2f, 2.5f) * unit);
            var length = size.Y * (0.46f - (0.3f * outward)) * (0.8f + (0.4f * SoftNoise.Dot(i, (int)(seed * 999), 73)));
            sheet.Ink([start, start + (new Vector2(-0.1f, 0.5f) * length), start + (new Vector2(-0.34f, 1) * length)], pen * 0.55f, look.Ink, 0.62f, 0.3f, 0.45f);
        }
    }

    /// <summary>A low hill is one soft line. Some have a smaller brother behind them.</summary>
    public static void Hill(MapHand hand, Vector2 foot, Vector2 size, float seed)
    {
        const float brothers = 0.62f;
        if (seed <= brothers || hand.Frame.IsSmall)
        {
            Dome(hand, foot, size, seed);
            return;
        }
        Dome(hand, foot + (size * new Vector2(0.3f, -0.1f)), size * new Vector2(0.62f, 0.72f), seed * 0.37f);
        Dome(hand, foot - new Vector2(size.X * 0.1f, 0), size * new Vector2(0.85f, 1), seed);
    }

    /// <summary>Two thin lines of sand.</summary>
    public static void Dune(MapHand hand, Vector2 middle, float half)
    {
        Vector2 At(float x, float y) => middle + (new Vector2(x, y) * half);
        var (color, small) = (hand.Look.Shade, hand.Frame.IsSmall ? 0.7f : 1);
        hand.Sheet.Fill(Lines.Soft(At(-0.35f, -0.17f), At(0.25f, 0), At(1, 0.1f), At(0.3f, 0.22f), At(-0.1f, 0.08f), At(-0.35f, -0.17f)), hand.Look.Slope, 0.45f * hand.Look.Paint);
        hand.Sheet.Ink(Lines.Soft(At(-1, 0.06f), At(-0.35f, -0.17f), At(0.25f, 0), At(1, 0.1f)), 1.7f * small, color, 0.8f, 0.4f, 0.45f);
        hand.Sheet.Ink(Lines.Soft(At(-0.35f, 0.3f), At(0.1f, 0.2f), At(0.6f, 0.32f)), 1.2f * small, color, 0.55f, 0.4f, 0.45f);
    }

    private static void Dome(MapHand hand, Vector2 foot, Vector2 size, float seed)
    {
        var (look, unit, top) = (hand.Look, hand.Frame.Unit, ((seed * 7 % 1) - 0.5f) * 0.36f);
        Vector2 At(float x)
        {
            var away = MathF.Abs(x - top) / (x < top ? 1 + top : 1 - top);
            return foot + (new Vector2(x / 2, -MathF.Pow(0.5f + (0.5f * MathF.Cos(away * MathF.PI * 0.93f)), 0.8f)) * size);
        }
        List<Vector2> line = [.. Enumerable.Range(0, Points + 1).Select(i => At((i * 2f / Points) - 1))];
        hand.Sheet.Fill([.. line, foot + new Vector2(0, size.Y * 0.12f)], pixel =>
        {
            var up = Math.Clamp((foot.Y + (size.Y * 0.1f) - pixel.Y) / (size.Y * 0.7f), 0, 1);
            var dark = Math.Clamp(((pixel.X - foot.X) / size.X) - (top / 2), 0, 0.32f) * 1.3f;
            return (Vector3.Lerp(Vector3.Lerp(look.Paper, look.Slope, look.Paint * (0.4f + (0.5f * up))), look.Shade, dark * look.Paint), MathF.Min(1, up * 1.7f));
        });
        hand.Sheet.Ink(line, hand.Frame.IsSmall ? 1.25f : 1.8f, look.Ink, 0.92f, 0.4f, 0.22f, share => 0.7f + (0.75f * MathF.Exp(-(share - 0.62f) * (share - 0.62f) * 14)));
        for (var i = 1; !hand.Frame.IsSmall && i <= 2 + (int)(seed * 13 % 3); i++)
        {
            var start = At(float.Lerp(top, 1, 0.12f + (0.2f * i))) + (new Vector2(-1.5f, 3) * unit);
            var length = size.Y * (0.42f - (0.08f * i));
            hand.Sheet.Ink([start, start + (new Vector2(0.16f, 0.5f) * length), start + (new Vector2(0.1f, 1) * length)], 0.9f, look.Ink, 0.55f, 0.2f, 0.45f);
        }
    }
}
