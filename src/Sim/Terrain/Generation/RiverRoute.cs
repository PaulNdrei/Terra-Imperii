using Terra.Sim.Core;

namespace Terra.Sim.Terrain.Generation;

/// <summary>The line of the river, from the east edge of the map to the sea. It takes the low ground.</summary>
internal static class RiverRoute
{
    private const int One = WholeMath.One;
    private const int Step = 8_000;
    private const int Columns = (LandDraft.Side * Land.CellSize / Step) + 1;
    private const int Rows = (LandDraft.Side * Land.CellSize / Step) + 1;

    /// <summary>Places along the river, about one metre apart, from the source to the mouth.</summary>
    public static List<(int X, int Z)> Find(LandDraft draft, FixedNoise noise)
    {
        var line = Cheapest(draft, noise);
        for (var pass = 0; pass < 3; pass++)
        {
            line = Chaikin(line);
        }
        line = Soften(line, 24);
        // A push to the side that changes from place to place makes the bends. The ends stay where they are.
        List<(int X, int Z)> bent = [.. line.Select((at, index) =>
        {
            var share = Math.Min(One, Math.Min(index, line.Count - 1 - index) * One / 60);
            var x = at.X + (int)((long)Push(noise, 11, at) * share / One);
            var z = at.Z + (int)((long)Push(noise, 12, at) * share / One);
            return (Math.Clamp(x, 0, draft.Width), Math.Clamp(z, 0, draft.Depth));
        })];
        // The mouth goes on into the sea, so that no bar of sand closes it.
        var mouth = bent[^1];
        bent.AddRange(Enumerable.Range(1, 16).Select(metres => (Math.Max(0, mouth.X - (metres * 1_000)), mouth.Z)));
        return bent;
    }

    private static int Push(FixedNoise noise, int layer, (int X, int Z) at) =>
        (int)(30_000L * noise.At(layer, at.X, at.Z, 112_000) / One);

    // Dijkstra's search for the cheapest way. The number of a node is in its priority, so that equal costs
    // never depend on the queue of .NET.
    private static List<(int X, int Z)> Cheapest(LandDraft draft, FixedNoise noise)
    {
        var cost = new long[Columns * Rows];
        var from = new int[Columns * Rows];
        Array.Fill(cost, long.MaxValue);
        var source = ((Rows / 4 + noise.Below(Rows / 2, 10, 0, 0)) * Columns) + Columns - 1;
        cost[source] = 0;
        from[source] = -1;
        var open = new PriorityQueue<int, long>();
        open.Enqueue(source, source);
        var node = source;
        while (open.TryDequeue(out node, out var priority))
        {
            var (c, r) = (node % Columns, node / Columns);
            if (draft.Height[draft.Nearest(c * Step, r * Step)] < 0)
            {
                break;
            }
            if (priority >> 32 > cost[node])
            {
                continue;
            }
            for (var i = 0; i < 9; i++)
            {
                var (nextColumn, nextRow) = (c + (i % 3) - 1, r + (i / 3) - 1);
                if (i == 4 || nextColumn < 0 || nextRow < 0 || nextColumn >= Columns || nextRow >= Rows)
                {
                    continue;
                }
                var next = (nextRow * Columns) + nextColumn;
                var total = cost[node] + ((i % 2 == 0 ? 14 : 10) * Weight(draft, noise, nextColumn, nextRow));
                if (total < cost[next])
                {
                    cost[next] = total;
                    from[next] = node;
                    open.Enqueue(next, (total << 32) | (uint)next);
                }
            }
        }
        List<(int X, int Z)> line = [];
        for (; node >= 0; node = from[node])
        {
            line.Add((node % Columns * Step, node / Columns * Step));
        }
        line.Reverse();
        return line;
    }

    // In thousandths. High ground costs more, and the noise gives the river a reason to turn.
    private static long Weight(LandDraft draft, FixedNoise noise, int c, int r)
    {
        var (x, z) = (c * Step, r * Step);
        long high = 1000 + Math.Max(0, draft.Height[draft.Nearest(x, z)]);
        long turn = Math.Max(200, 1000 + (1600L * noise.At(9, x, z, 96_000) / One));
        // The river stays away from the north and south edges.
        var edge = r < 10 || r >= Rows - 10 ? 6 : 1;
        return high * turn * edge / 1000;
    }

    // Each place moves to the middle of its neighbours, so that the turns of the grid become round. The ends stay.
    private static List<(int X, int Z)> Soften(List<(int X, int Z)> line, int reach) =>
        [.. line.Select((_, index) =>
        {
            var side = Math.Min(reach, Math.Min(index, line.Count - 1 - index));
            long x = 0;
            long z = 0;
            for (var i = index - side; i <= index + side; i++)
            {
                x += line[i].X;
                z += line[i].Z;
            }
            return ((int)(x / ((2 * side) + 1)), (int)(z / ((2 * side) + 1)));
        })];

    // Each pass cuts off the corners of the line.
    private static List<(int X, int Z)> Chaikin(List<(int X, int Z)> line)
    {
        List<(int X, int Z)> soft = [line[0]];
        for (var i = 0; i + 1 < line.Count; i++)
        {
            var (a, b) = (line[i], line[i + 1]);
            soft.Add((((3 * a.X) + b.X) / 4, ((3 * a.Z) + b.Z) / 4));
            soft.Add(((a.X + (3 * b.X)) / 4, (a.Z + (3 * b.Z)) / 4));
        }
        soft.Add(line[^1]);
        return soft;
    }
}
