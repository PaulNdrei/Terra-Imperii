namespace Terra.Game.Land;

/// <summary>Distances over a grid of corners, in metres.</summary>
internal static class Distances
{
    public const float Unreached = 1e6f;

    /// <summary>
    /// The distance from each corner to the nearest target. It goes over the corners two times, and each corner adds
    /// a step to its neighbours before it (a chamfer distance).
    /// </summary>
    public static float[] To(int wide, int high, Func<int, bool> isTarget)
    {
        const float straight = Relief.Cell;
        const float diagonal = Relief.Cell * 1.4f;
        var distance = new float[wide * high];
        for (var i = 0; i < distance.Length; i++)
        {
            distance[i] = isTarget(i) ? 0 : Unreached;
        }
        void Spread(int from, int to, int step)
        {
            for (var i = from; i != to; i += step)
            {
                var (column, row) = (i % wide, i / wide);
                var hasSide = step > 0 ? column > 0 : column < wide - 1;
                var hasOther = step > 0 ? column < wide - 1 : column > 0;
                var best = distance[i];
                if (hasSide)
                {
                    best = Math.Min(best, distance[i - step] + straight);
                }
                if (step > 0 ? row > 0 : row < high - 1)
                {
                    var before = i - (step * wide);
                    best = Math.Min(best, distance[before] + straight);
                    best = hasSide ? Math.Min(best, distance[before - step] + diagonal) : best;
                    best = hasOther ? Math.Min(best, distance[before + step] + diagonal) : best;
                }
                distance[i] = best;
            }
        }
        Spread(0, distance.Length, 1);
        Spread(distance.Length - 1, -1, -1);
        return distance;
    }

    /// <summary>The number of steps from each corner to the nearest start, over open corners only.</summary>
    public static float[] Along(int wide, Func<int, bool> isStart, bool[] open)
    {
        var steps = new float[open.Length];
        var queue = new Queue<int>();
        for (var i = 0; i < steps.Length; i++)
        {
            steps[i] = isStart(i) ? 0 : Unreached;
            if (steps[i] == 0)
            {
                queue.Enqueue(i);
            }
        }
        while (queue.TryDequeue(out var place))
        {
            for (var i = 0; i < 9; i++)
            {
                var (column, row) = ((place % wide) + (i % 3) - 1, (place / wide) + (i / 3) - 1);
                if (column < 0 || row < 0 || column >= wide || row >= open.Length / wide)
                {
                    continue;
                }
                var next = (row * wide) + column;
                if (open[next] && steps[next] == Unreached)
                {
                    steps[next] = steps[place] + 1;
                    queue.Enqueue(next);
                }
            }
        }
        return steps;
    }

    /// <summary>Each value becomes the average of the square around it. Two passes give a soft result.</summary>
    public static void Blur(float[] values, int wide, int radius, int passes = 2)
    {
        var high = values.Length / wide;
        var other = new float[values.Length];
        for (var pass = 0; pass < passes; pass++)
        {
            Parallel.For(0, high, row => Slide(values, other, row * wide, 1, wide, radius));
            Parallel.For(0, wide, column => Slide(other, values, column, wide, high, radius));
        }
    }

    private static void Slide(float[] from, float[] to, int start, int step, int count, int radius)
    {
        var sum = 0f;
        float At(int i) => from[start + (Math.Clamp(i, 0, count - 1) * step)];
        for (var i = -radius; i <= radius; i++)
        {
            sum += At(i);
        }
        for (var i = 0; i < count; i++)
        {
            to[start + (i * step)] = sum / ((2 * radius) + 1);
            sum += At(i + radius + 1) - At(i - radius);
        }
    }
}
