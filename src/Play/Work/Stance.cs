using System.Numerics;

namespace Terra.Play.Work;

/// <summary>
/// Where a body stands to hit a round thing, such as a trunk, so that the edge of its tool meets the surface. Each
/// animation hits at one place before the body, so the body must come to the thing and not the tool. All lengths are
/// metres on the ground: X is east and Y is south.
/// </summary>
/// <param name="Place">The place of the feet.</param>
/// <param name="Direction">The side of the front. 0 is to the south, and it grows to the east.</param>
public readonly record struct Stance(Vector2 Place, float Direction)
{
    /// <summary>How deep an edge goes into the wood or the stone.</summary>
    public const float Bite = 0.04f;

    /// <param name="from">The body comes from this side.</param>
    /// <param name="middle">The middle of the thing.</param>
    /// <param name="radius">The radius of the thing at the height of the hit.</param>
    /// <param name="edge">The edge of the tool at the hit, for a body at zero that looks to the south.</param>
    /// <param name="cut">The way of the edge at the hit, in the same form.</param>
    public static Stance At(Vector2 from, Vector2 middle, float radius, Vector2 edge, Vector2 cut)
    {
        // The tool swings from the side. The body looks only half as much to the side, or it would not see its work.
        var into = Unit(Unit(cut) + Vector2.UnitY);
        var goal = edge + (into * Math.Max(0, radius - Bite));
        var way = Unit(middle - from);
        var direction = Angle(way) - Angle(goal);
        return new(middle - (way * goal.Length()), MathF.IEEERemainder(direction, MathF.Tau));
    }

    /// <summary>Where a point before the body is on the ground.</summary>
    public Vector2 ToGround(Vector2 point)
    {
        var (sin, cos) = MathF.SinCos(Direction);
        return Place + new Vector2((point.X * cos) + (point.Y * sin), (point.Y * cos) - (point.X * sin));
    }

    private static float Angle(Vector2 way) => MathF.Atan2(way.X, way.Y);

    private static Vector2 Unit(Vector2 way) => way.LengthSquared() < 1e-6f ? Vector2.UnitY : Vector2.Normalize(way);
}
