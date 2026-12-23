using Godot;
using Terra.Sim.Terrain;

namespace Terra.Game.Borders;

/// <summary>Turns the stairs of the cells around an area into round lines.</summary>
internal static class BorderLines
{
    private const int Rounds = 12;

    /// <summary>The closed lines around the cells, in cells. The area is on the right side of the way.</summary>
    public static IReadOnlyList<Vector2[]> Of(Func<Cell, bool> isInside, IReadOnlyCollection<Cell> area)
    {
        // One step for each side of a cell with foreign ground beyond it.
        var next = new Dictionary<Vector2I, List<Vector2I>>();
        void Step(int c, int r, int toC, int toR)
        {
            if (!next.TryGetValue(new(c, r), out var ways))
            {
                next[new(c, r)] = ways = [];
            }
            ways.Add(new(toC, toR));
        }
        foreach (var cell in area.Where(isInside))
        {
            var (c, r) = (cell.C, cell.R);
            if (!isInside(new(c, r - 1)))
            {
                Step(c, r, c + 1, r);
            }
            if (!isInside(new(c + 1, r)))
            {
                Step(c + 1, r, c + 1, r + 1);
            }
            if (!isInside(new(c, r + 1)))
            {
                Step(c + 1, r + 1, c, r + 1);
            }
            if (!isInside(new(c - 1, r)))
            {
                Step(c, r + 1, c, r);
            }
        }
        List<Vector2[]> lines = [];
        while (next.Count > 0)
        {
            List<Vector2> line = [];
            var at = next.Keys.First();
            while (next.TryGetValue(at, out var ways))
            {
                line.Add(at);
                var to = ways[^1];
                ways.RemoveAt(ways.Count - 1);
                if (ways.Count == 0)
                {
                    next.Remove(at);
                }
                at = to;
            }
            lines.Add(Round([.. line]));
        }
        return lines;
    }

    // Each point goes to the middle of its neighbors, some times.
    private static Vector2[] Round(Vector2[] line)
    {
        for (var round = 0; round < Rounds; round++)
        {
            var before = line;
            line = [.. before.Select((at, i) =>
                (before[(i + before.Length - 2) % before.Length] + before[(i + before.Length - 1) % before.Length] + at
                    + before[(i + 1) % before.Length] + before[(i + 2) % before.Length]) / 5)];
        }
        return line;
    }
}
