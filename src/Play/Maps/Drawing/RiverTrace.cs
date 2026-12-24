using System.Numerics;
using Terra.Sim.Terrain;

namespace Terra.Play.Maps.Drawing;

/// <summary>A river as one line from its source to its mouth, in places from 0 to 1.</summary>
/// <param name="Line">The middle of the water.</param>
/// <param name="HasSource">It begins on this land, and not outside it.</param>
/// <param name="HasMouth">It ends in the sea or outside this land. Another river ends in dry ground.</param>
internal sealed record RiverTrace(IReadOnlyList<Vector2> Line, bool HasSource, bool HasMouth)
{
    // The ground of a river can have holes, such as a ford, so a step may jump over one corner.
    private const int Jump = 2;
    private const int Shortest = 40;

    public static List<RiverTrace> Of(Land land)
    {
        var side = land.Columns + 1;
        var isSeen = new bool[side * side];
        List<RiverTrace> rivers = [];
        for (var at = 0; at < isSeen.Length; at++)
        {
            if (isSeen[at] || !IsRiver(land, at % side, at / side))
            {
                continue;
            }
            // The place that is the farthest from any other place is one end, and the farthest from there is the other end.
            var some = Walk(land, at, out _);
            some.ForEach(place => isSeen[place] = true);
            if (some.Count >= Shortest)
            {
                var other = Walk(land, some[^1], out var back)[^1];
                List<int> way = [];
                for (var place = other; place >= 0; place = back[place])
                {
                    way.Add(place);
                }
                rivers.Add(Finish(land, way));
            }
        }
        return rivers;
    }

    private static bool IsRiver(Land land, int column, int row) =>
        column >= 0 && row >= 0 && column <= land.Columns && row <= land.Rows && land.GroundAt(column * Land.CellSize, row * Land.CellSize) == Ground.River;

    private static List<int> Walk(Land land, int from, out Dictionary<int, int> back)
    {
        var side = land.Columns + 1;
        back = new() { [from] = -1 };
        List<int> places = [from];
        for (var i = 0; i < places.Count; i++)
        {
            for (var row = -Jump; row <= Jump; row++)
            {
                for (var column = -Jump; column <= Jump; column++)
                {
                    var (c, r) = ((places[i] % side) + column, (places[i] / side) + row);
                    if (IsRiver(land, c, r) && back.TryAdd((r * side) + c, places[i]))
                    {
                        places.Add((r * side) + c);
                    }
                }
            }
        }
        return places;
    }

    private static RiverTrace Finish(Land land, List<int> way)
    {
        const float outside = 0.045f;
        var side = land.Columns + 1;
        int WaterAt(int place) => land.CornerWater(place % side, place / side);
        if (WaterAt(way[0]) < WaterAt(way[^1]))
        {
            way.Reverse();
        }
        List<Vector2> line = [.. way.Select(place => new Vector2(place % side, place / side) / land.Columns)];
        for (var i = 0; i < 3; i++)
        {
            line = Soft(line);
        }
        bool IsAtEdge(Vector2 place) => Vector2.Min(place, Vector2.One - place) is var room && MathF.Min(room.X, room.Y) < 0.015f;
        Vector2 Onward(int end, int before) => line[end] + (Vector2.Normalize(line[end] - line[before]) * outside);
        var hasSource = !IsAtEdge(line[0]);
        var near = Math.Min(8, line.Count - 1);
        var hasMouth = IsAtEdge(line[^1]) || IsNearSea(land, line[^1]);
        if (hasMouth)
        {
            // The last piece leaves the land. The sea takes its color away.
            line.Add(Onward(line.Count - 1, line.Count - 1 - near));
        }
        if (!hasSource)
        {
            line.Insert(0, Onward(0, near));
        }
        return new(line, hasSource, hasMouth);
    }

    private static bool IsNearSea(Land land, Vector2 place)
    {
        const int reach = 12;
        var (column, row) = ((int)(place.X * land.Columns), (int)(place.Y * land.Rows));
        return Enumerable.Range(0, ((2 * reach) + 1) * ((2 * reach) + 1)).Any(i =>
            land.GroundAt((column + (i % ((2 * reach) + 1)) - reach) * Land.CellSize, (row + (i / ((2 * reach) + 1)) - reach) * Land.CellSize) == Ground.Sea);
    }

    private static List<Vector2> Soft(List<Vector2> line)
    {
        const int reach = 5;
        return [.. line.Select((_, i) =>
        {
            var near = Math.Min(reach, Math.Min(i, line.Count - 1 - i));
            return line[(i - near)..(i + near + 1)].Aggregate(Vector2.Add) / ((2 * near) + 1);
        })];
    }
}
