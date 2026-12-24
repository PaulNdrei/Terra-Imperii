using System.Numerics;

namespace Terra.Play.Work;

/// <summary>
/// The ground of a building that people go around, as a rectangle. The rules know only that a builder is at the site, so
/// the picture finds the way along its sides. In metres: X is east and Y is south.
/// </summary>
public readonly record struct Fence(Vector2 Low, Vector2 High)
{
    // So near is the same place.
    private const float Same = 0.002f;

    /// <summary>Where to go now to come to the goal.</summary>
    /// <param name="from">The place of the body.</param>
    /// <param name="goal">The place where it wants to be.</param>
    /// <param name="way">The side of the front at the goal. A goal inside is reached straight from that side.</param>
    /// <param name="stood">The side of the front at the place inside where the body was, so it goes back the same way.</param>
    public Vector2 Next(Vector2 from, Vector2 goal, Vector2? way, Vector2? stood = null)
    {
        var gate = way is { } front && IsInside(goal) ? Edge(goal, -front) : Outside(goal);
        if (IsInside(from))
        {
            // Straight in the lane before the goal, else out of it first.
            return OnLine(from, gate, goal) ? goal : stood is { } side ? Edge(from, -side) : Outside(from);
        }
        if (Vector2.Distance(from, gate) < Same)
        {
            return IsInside(goal) && way is null ? gate : goal;
        }
        if (!Parts(from, gate))
        {
            return gate;
        }
        Vector2[] corners = [Low, new(High.X, Low.Y), High, new(Low.X, High.Y)];
        var (best, next) = (float.MaxValue, gate);
        for (var start = 0; start < 4; start++)
        {
            foreach (var turn in (int[])[1, 3])
            {
                var (at, far) = (corners[start], Vector2.Distance(from, corners[start]));
                if (far < Same || Parts(from, at))
                {
                    continue;
                }
                for (var i = 1; i < 4 && Parts(at, gate); i++)
                {
                    var corner = corners[(start + (i * turn)) % 4];
                    (at, far) = (corner, far + Vector2.Distance(at, corner));
                }
                far += Vector2.Distance(at, gate);
                (best, next) = far < best ? (far, corners[start]) : (best, next);
            }
        }
        return next;
    }

    /// <summary>The straight way between two places goes through the ground. Along a side does not count.</summary>
    public bool Parts(Vector2 from, Vector2 to)
    {
        var (first, last, way) = (0f, 1f, to - from);
        for (var axis = 0; axis < 2; axis++)
        {
            var (start, step, low, high) = (from[axis], way[axis], Low[axis] + Same, High[axis] - Same);
            if (MathF.Abs(step) < 1e-6f)
            {
                if (start <= low || start >= high)
                {
                    return false;
                }
                continue;
            }
            var (one, other) = ((low - start) / step, (high - start) / step);
            (first, last) = (MathF.Max(first, MathF.Min(one, other)), MathF.Min(last, MathF.Max(one, other)));
        }
        return first < last;
    }

    /// <summary>The place itself, or the nearest one at a side when it is inside.</summary>
    public Vector2 Outside(Vector2 at)
    {
        if (!IsInside(at))
        {
            return at;
        }
        Vector2[] sides = [at with { X = Low.X }, at with { X = High.X }, at with { Y = Low.Y }, at with { Y = High.Y }];
        return sides.MinBy(side => Vector2.DistanceSquared(side, at));
    }

    public bool IsInside(Vector2 at) => at.X > Low.X + Same && at.X < High.X - Same && at.Y > Low.Y + Same && at.Y < High.Y - Same;

    // From a place inside along one of the four ways to the side.
    private Vector2 Edge(Vector2 at, Vector2 way) => MathF.Abs(way.X) > MathF.Abs(way.Y)
        ? at with { X = way.X > 0 ? High.X : Low.X }
        : at with { Y = way.Y > 0 ? High.Y : Low.Y };

    private static bool OnLine(Vector2 at, Vector2 from, Vector2 to)
    {
        var way = to - from;
        var far = way.Length();
        return far > Same && MathF.Abs(((at.X - from.X) * way.Y) - ((at.Y - from.Y) * way.X)) / far < 0.02f
            && Vector2.Dot(at - from, way) >= 0 && Vector2.Dot(at - to, way) <= Same;
    }
}
