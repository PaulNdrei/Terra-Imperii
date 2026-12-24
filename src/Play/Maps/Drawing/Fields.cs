using System.Numerics;

namespace Terra.Play.Maps.Drawing;

/// <summary>Values on a square grid of <see cref="Side"/> cells: their soft form, distances and lines of equal value.</summary>
internal static class Fields
{
    public const int Side = 384;

    /// <summary>The value at a place from 0 to 1.</summary>
    public static float At(float[] field, Vector2 place)
    {
        var cell = Vector2.Clamp((place * Side) - new Vector2(0.5f), Vector2.Zero, new(Side - 1.001f));
        var (column, row) = ((int)cell.X, (int)cell.Y);
        var at = (row * Side) + column;
        return float.Lerp(
            float.Lerp(field[at], field[at + 1], cell.X - column),
            float.Lerp(field[at + Side], field[at + Side + 1], cell.X - column),
            cell.Y - row);
    }

    /// <summary>The middle of a cell, from 0 to 1.</summary>
    public static Vector2 PlaceOf(int column, int row) => new((column + 0.5f) / Side, (row + 0.5f) / Side);

    /// <summary>Each value mixed with those around it. The spread is in cells.</summary>
    public static float[] Soft(float[] field, float spread)
    {
        var reach = (int)MathF.Ceiling(spread * 2.5f);
        float[] weights = [.. Enumerable.Range(-reach, (2 * reach) + 1).Select(i => MathF.Exp(-i * i / (2 * spread * spread)))];
        var all = weights.Sum();
        var (rows, both) = (new float[field.Length], new float[field.Length]);
        for (var at = 0; at < field.Length; at++)
        {
            var (row, column) = (at / Side, at % Side);
            for (var i = -reach; i <= reach; i++)
            {
                rows[at] += field[(row * Side) + Math.Clamp(column + i, 0, Side - 1)] * weights[i + reach] / all;
            }
        }
        for (var row = 0; row < Side; row++)
        {
            for (var i = -reach; i <= reach; i++)
            {
                var (from, weight) = (Math.Clamp(row + i, 0, Side - 1) * Side, weights[i + reach] / all);
                for (var column = 0; column < Side; column++)
                {
                    both[(row * Side) + column] += rows[from + column] * weight;
                }
            }
        }
        return both;
    }

    /// <summary>The cells from each cell to the nearest one that is chosen (Felzenszwalb and Huttenlocher).</summary>
    public static float[] Distance(Func<int, bool> isChosen)
    {
        const float far = 1e6f;
        float[] squares = [.. Enumerable.Range(0, Side * Side).Select(at => isChosen(at) ? 0 : far)];
        for (var i = 0; i < Side; i++)
        {
            Pass(squares, i, Side);
        }
        for (var i = 0; i < Side; i++)
        {
            Pass(squares, i * Side, 1);
        }
        return [.. squares.Select(square => MathF.Min(Side, MathF.Sqrt(square)))];
    }

    private static void Pass(float[] squares, int first, int step)
    {
        Span<float> line = stackalloc float[Side];
        Span<float> starts = stackalloc float[Side + 1];
        Span<int> bows = stackalloc int[Side];
        for (var i = 0; i < Side; i++)
        {
            line[i] = squares[first + (i * step)];
        }
        var last = 0;
        (starts[0], starts[1]) = (float.MinValue, float.MaxValue);
        for (var i = 1; i < Side; i++)
        {
            float Meet(Span<float> values, int bow) => (values[i] + (i * i) - values[bow] - (bow * bow)) / (2f * (i - bow));
            var start = Meet(line, bows[last]);
            while (last > 0 && start <= starts[last])
            {
                start = Meet(line, bows[--last]);
            }
            (bows[++last], starts[last], starts[last + 1]) = (i, start, float.MaxValue);
        }
        last = 0;
        for (var i = 0; i < Side; i++)
        {
            while (starts[last + 1] < i)
            {
                last++;
            }
            squares[first + (i * step)] = ((i - bows[last]) * (i - bows[last])) + line[bows[last]];
        }
    }

    /// <summary>
    /// The lines where the field has this value, as places from 0 to 1. The higher side is always on the right hand. A line
    /// ends only outside the grid.
    /// </summary>
    public static List<List<Vector2>> Contours(float[] field, float level)
    {
        Dictionary<int, int> next = [];
        Dictionary<int, Vector2> places = [];
        float Value(int column, int row) => field[(Math.Clamp(row, 0, Side - 1) * Side) + Math.Clamp(column, 0, Side - 1)];

        // An edge between two middles of cells, to the east or to the south.
        int Edge(int column, int row, bool isDown)
        {
            var key = ((((row + 1) * (Side + 2)) + column + 1) * 2) + (isDown ? 1 : 0);
            var (from, to) = (Value(column, row), isDown ? Value(column, row + 1) : Value(column + 1, row));
            var share = Math.Clamp((level - from) / (to - from), 0, 1);
            places[key] = PlaceOf(column, row) + ((isDown ? new Vector2(0, share) : new Vector2(share, 0)) / Side);
            return key;
        }
        for (var row = -1; row < Side; row++)
        {
            for (var column = -1; column < Side; column++)
            {
                Span<bool> isHigh = [Value(column, row) >= level, Value(column + 1, row) >= level, Value(column + 1, row + 1) >= level, Value(column, row + 1) >= level];
                if (isHigh.IndexOf(!isHigh[0]) < 0)
                {
                    continue;
                }
                List<int> starts = [], ends = [];
                for (var corner = 0; corner < isHigh.Length; corner++)
                {
                    if (isHigh[corner] != isHigh[(corner + 1) % isHigh.Length])
                    {
                        var edge = corner switch { 0 => Edge(column, row, false), 1 => Edge(column + 1, row, true), 2 => Edge(column, row + 1, false), _ => Edge(column, row, true) };
                        (isHigh[corner] ? starts : ends).Add(edge);
                    }
                }
                foreach (var (start, end) in starts.Zip(ends))
                {
                    next[start] = end;
                }
            }
        }
        return Join(next, places);
    }

    private static List<List<Vector2>> Join(Dictionary<int, int> next, Dictionary<int, Vector2> places)
    {
        const int fewest = 7;
        var ends = next.Values.ToHashSet();
        List<List<Vector2>> lines = [];
        foreach (var first in next.Keys.Where(edge => !ends.Contains(edge)).Concat(next.Keys).ToArray())
        {
            List<Vector2> line = [];
            for (var edge = first; next.Remove(edge, out var after); edge = after)
            {
                line.Add(places[edge]);
                if (!next.ContainsKey(after))
                {
                    line.Add(places[after]);
                }
            }
            if (line.Count >= fewest)
            {
                lines.Add(line);
            }
        }
        return lines;
    }
}
