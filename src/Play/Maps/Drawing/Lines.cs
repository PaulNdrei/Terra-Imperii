using System.Numerics;

namespace Terra.Play.Maps.Drawing;

/// <summary>Forms of points for the pen and the brush.</summary>
internal static class Lines
{
    /// <summary>The same line with a point at each step.</summary>
    public static List<Vector2> Even(IReadOnlyList<Vector2> path, float step)
    {
        List<Vector2> even = [path[0]];
        var left = step;
        for (var i = 1; i < path.Count; i++)
        {
            var length = Vector2.Distance(path[i - 1], path[i]);
            for (; left < length; left += step)
            {
                even.Add(Vector2.Lerp(path[i - 1], path[i], left / length));
            }
            left -= length;
        }
        if (Vector2.Distance(even[^1], path[^1]) > step * 0.3f)
        {
            even.Add(path[^1]);
        }
        return even;
    }

    /// <summary>A soft line through all points (Catmull-Rom).</summary>
    public static List<Vector2> Soft(params ReadOnlySpan<Vector2> knots)
    {
        const int steps = 8;
        List<Vector2> line = [];
        for (var i = 0; i + 1 < knots.Length; i++)
        {
            var (before, from, to, after) = (knots[Math.Max(0, i - 1)], knots[i], knots[i + 1], knots[Math.Min(knots.Length - 1, i + 2)]);
            for (var j = 0; j < steps; j++)
            {
                line.Add(Between(before, from, to, after, j / (float)steps));
            }
        }
        line.Add(knots[^1]);
        return line;
    }

    public static Vector2[] Circle(Vector2 middle, float radius, int points)
    {
        var circle = new Vector2[points + 1];
        for (var i = 0; i <= points; i++)
        {
            var (sin, cos) = MathF.SinCos(i * MathF.Tau / points);
            circle[i] = middle + (new Vector2(cos, sin) * radius);
        }
        return circle;
    }

    /// <summary>The line with its first point again at the end.</summary>
    public static Vector2[] Closed(params ReadOnlySpan<Vector2> form) => [.. form, form[0]];

    private static Vector2 Between(Vector2 before, Vector2 from, Vector2 to, Vector2 after, float share) =>
        0.5f * ((2 * from) + ((to - before) * share) + (((2 * before) - (5 * from) + (4 * to) - after) * share * share) + (((3 * from) - before - (3 * to) + after) * share * share * share));
}
