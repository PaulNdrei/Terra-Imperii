namespace Terra.Play.Motion;

/// <summary>One picture of a camera trip, as brightness only. The search needs no color, and this is four times smaller.</summary>
public sealed record Frame(int Wide, int High, byte[] Light)
{
    /// <summary>Reads a picture with four bytes for each pixel: red, green, blue and one more.</summary>
    public static Frame Of(int wide, int high, byte[] pixels)
    {
        var light = new byte[wide * high];
        Parallel.For(0, high, row =>
        {
            for (var i = row * wide; i < (row + 1) * wide; i++)
            {
                light[i] = (byte)(((2 * pixels[i * 4]) + (5 * pixels[(i * 4) + 1]) + pixels[(i * 4) + 2]) >> 3);
            }
        });
        return new(wide, high, light);
    }
}

/// <summary>A place of the picture where something is wrong, in pixels. A larger strength is easier to see.</summary>
/// <param name="Worst">The middle of the tile that changes the most.</param>
public readonly record struct Patch(int Left, int Top, int Right, int Bottom, double Strength, (int X, int Y) Worst)
{
    public (int X, int Y) Middle => ((Left + Right) / 2, (Top + Bottom) / 2);

    public int Length => Math.Max(Right - Left, Bottom - Top);

    /// <summary>
    /// True when the patches are in most parts of the picture. Then one cause changed everything, such as the light, and
    /// one alarm says more than a hundred.
    /// </summary>
    public static bool AreEverywhere(IReadOnlyList<Patch> patches, int wide, int high)
    {
        const int parts = 4;
        const int most = 11;
        var touched = new HashSet<(int, int)>();
        foreach (var patch in patches)
        {
            for (var row = patch.Top * parts / high; row <= (patch.Bottom - 1) * parts / high; row++)
            {
                for (var column = patch.Left * parts / wide; column <= (patch.Right - 1) * parts / wide; column++)
                {
                    touched.Add((column, row));
                }
            }
        }
        return touched.Count >= most;
    }

    /// <summary>Makes one patch from all tiles that touch each other, so that one tree gives one alarm.</summary>
    /// <param name="scores">One value for each tile. A tile over 0 is wrong.</param>
    /// <param name="wide">The number of tiles in a row.</param>
    /// <param name="tile">The length of a tile, in pixels.</param>
    internal static List<Patch> Join(double[] scores, int wide, int tile)
    {
        var found = new List<Patch>();
        var seen = new bool[scores.Length];
        var open = new Stack<int>();
        for (var first = 0; first < scores.Length; first++)
        {
            if (seen[first] || scores[first] <= 0)
            {
                continue;
            }
            var (left, top, right, bottom, sum) = (int.MaxValue, int.MaxValue, 0, 0, 0.0);
            var worst = first;
            seen[first] = true;
            open.Push(first);
            while (open.TryPop(out var at))
            {
                var (column, row) = (at % wide, at / wide);
                (left, right) = (Math.Min(left, column), Math.Max(right, column + 1));
                (top, bottom) = (Math.Min(top, row), Math.Max(bottom, row + 1));
                sum += scores[at];
                worst = scores[at] > scores[worst] ? at : worst;
                for (var side = 0; side < 9; side++)
                {
                    var (c, r) = (column + (side % 3) - 1, row + (side / 3) - 1);
                    var next = (r * wide) + c;
                    if (c >= 0 && c < wide && r >= 0 && next < scores.Length && !seen[next] && scores[next] > 0)
                    {
                        seen[next] = true;
                        open.Push(next);
                    }
                }
            }
            found.Add(new(left * tile, top * tile, right * tile, bottom * tile, sum, ((worst % wide * tile) + (tile / 2), (worst / wide * tile) + (tile / 2))));
        }
        return found;
    }
}
