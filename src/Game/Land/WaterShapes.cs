using Godot;

namespace Terra.Game.Land;

/// <summary>
/// Changes the depth of the rules to what the eye must see. All lists have one value for each corner of a square area,
/// in metres. No Godot object is here, so a test can prove it.
/// </summary>
internal static class WaterShapes
{
    // The depth goes on for so many corners behind the last one that the rules know.
    private const int Reach = 12;

    /// <summary>
    /// The rules know the water only one corner behind the shore. The wet ground, the grass and the snow follow the depth,
    /// so the slope goes on some metres. Else their edge shows the squares of the map. On the way it also becomes dry
    /// slowly, because flat ground beside the water would end the slope with a step.
    /// </summary>
    public static void ContinueShore(float[] depth, float[] height, int size)
    {
        var level = new Dictionary<int, float>();
        var edge = Enumerable.Range(0, depth.Length).Where(i => depth[i] > Relief.Dry).ToList();
        foreach (var i in edge)
        {
            level[i] = depth[i] + height[i];
        }
        var known = Distances.To(size, size, i => depth[i] > Relief.Dry);
        for (var step = 0; step < Reach * 3 / 2; step++)
        {
            var next = new Dictionary<int, (float Sum, int Count)>();
            foreach (var i in edge)
            {
                foreach (var side in (ReadOnlySpan<int>)[-1, 1, -size, size])
                {
                    var place = i + side;
                    if (place >= 0 && place < depth.Length && !level.ContainsKey(place))
                    {
                        var (sum, count) = next.GetValueOrDefault(place);
                        next[place] = (sum + level[i], count + 1);
                    }
                }
            }
            edge = [.. next.Keys];
            foreach (var (place, (sum, count)) in next)
            {
                level[place] = sum / count;
                var away = Mathf.Clamp(known[place] / (Reach * Relief.Cell), 0, 1);
                depth[place] = Mathf.Lerp(Mathf.Clamp(level[place] - height[place], Relief.Dry, 0), Relief.Dry, away * away);
            }
        }
    }

    /// <summary>
    /// The depth that gives the water its color. A ford begins from one corner to the next, so clear water shows a straight
    /// step across the river. Here the deep water beside a ford becomes low slowly. Low water stays as it is, because the
    /// player must see how wide the ford is. `share` is 0 where the true depth stays.
    /// </summary>
    public static float[] SeenBed(float[] depth, float[] share, int size)
    {
        const int reach = 3;
        const int side = (2 * reach) + 1;
        var seen = (float[])depth.Clone();
        Parallel.For(reach, size - reach, row =>
        {
            for (var i = (row * size) + reach; i < ((row + 1) * size) - reach; i++)
            {
                if (share[i] <= 0 || depth[i] <= 0)
                {
                    continue;
                }
                var (sum, count) = (0f, 0);
                for (var near = 0; near < side * side; near++)
                {
                    var other = depth[i + (near % side) - reach + (((near / side) - reach) * size)];
                    if (other > 0)
                    {
                        (sum, count) = (sum + other, count + 1);
                    }
                }
                seen[i] = Mathf.Min(depth[i], Mathf.Lerp(depth[i], sum / count, share[i]));
            }
        });
        return seen;
    }

    /// <summary>
    /// The water breaks at a thing and in front of it. Behind the thing, the foam goes away along the river. All lengths
    /// are in corners. A thin thing such as a pile has less power than a stone.
    /// </summary>
    public static void Stir(float[] foam, int size, Vector2 at, float wide, Vector2 flow, float power = 1)
    {
        const int reach = 4;
        var (column, row) = (Mathf.RoundToInt(at.X), Mathf.RoundToInt(at.Y));
        for (var r = Math.Max(row - reach, 0); r <= Math.Min(row + reach, size - 1); r++)
        {
            for (var c = Math.Max(column - reach, 0); c <= Math.Min(column + reach, size - 1); c++)
            {
                var to = new Vector2(c, r) - at;
                var (behind, beside) = flow == Vector2.Zero ? (to.X, to.Y) : (to.Dot(flow), to.Cross(flow));
                behind /= behind > 0 ? wide * 1.8f : wide;
                var here = power * Mathf.Exp(-(behind * behind) - (beside * beside / (wide * wide)));
                foam[(r * size) + c] = Mathf.Max(foam[(r * size) + c], here);
            }
        }
    }
}
