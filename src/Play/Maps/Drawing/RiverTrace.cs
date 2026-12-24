using System.Numerics;
using Terra.Sim.Terrain;

namespace Terra.Play.Maps.Drawing;

/// <summary>A river as one line from its source to its mouth, in places from 0 to 1.</summary>
/// <param name="Line">The middle of the water.</param>
/// <param name="HasSource">It begins on this land, and not outside it or in another arm.</param>
/// <param name="HasMouth">It ends in the sea, in another arm or outside this land. Another river ends in dry ground.</param>
/// <param name="JoinsAnother">It ends in another arm.</param>
internal sealed record RiverTrace(IReadOnlyList<Vector2> Line, bool HasSource, bool HasMouth, bool JoinsAnother)
{
    // The ground of a river can have holes, such as a ford, so a step may jump over one corner.
    private const int Jump = 2;
    private const int Shortest = 40;

    // The steps from the middle of one arm to the end of another one. A wide part of the water is not an arm.
    private const int ShortestArm = 12;

    public static List<RiverTrace> Of(Land land)
    {
        var side = land.Columns + 1;
        var isSeen = new bool[side * (land.Rows + 1)];
        List<RiverTrace> rivers = [];
        for (var at = 0; at < isSeen.Length; at++)
        {
            if (isSeen[at] || !IsRiver(land, at % side, at / side))
            {
                continue;
            }
            // The place that is the farthest from any other place is one end, and the farthest from there is the other end.
            var some = Walk(land, [at], out _);
            some.ForEach(place => isSeen[place] = true);
            if (some.Count < Shortest)
            {
                continue;
            }
            var other = Walk(land, [some[^1]], out var back)[^1];
            var way = WayFrom(other, back);
            List<RiverTrace> arms = [Finish(land, way, [], false)];

            // What is still far from each line is another arm. It ends at the nearest line.
            HashSet<int> done = [.. way];
            while (ArmBeside(land, done) is var (arm, isLoop))
            {
                arms.Add(Finish(land, arm, arms, isLoop));
                done.UnionWith(arm);
            }
            rivers.AddRange(arms);
        }
        return rivers;
    }

    // The longest way through water that no line shows yet. Around an island, it goes from one line to another one.
    private static (List<int> Way, bool IsLoop)? ArmBeside(Land land, HashSet<int> done)
    {
        const int meeting = 2 * Jump, apart = 2 * ShortestArm;
        var side = land.Columns + 1;
        int Between(int one, int other) => Math.Max(Math.Abs((one % side) - (other % side)), Math.Abs((one / side) - (other / side)));
        var end = Walk(land, done, out var back)[^1];
        var arm = WayFrom(end, back);

        // The way across a wide river is not longer than the river is wide.
        var middle = arm[arm.Count / 2];
        var toBank = Enumerable.Range(1, side).First(reach => Enumerable.Range(-reach, (2 * reach) + 1).Any(step =>
            !IsRiver(land, (middle % side) + step, (middle / side) - reach) || !IsRiver(land, (middle % side) + step, (middle / side) + reach)
            || !IsRiver(land, (middle % side) - reach, (middle / side) + step) || !IsRiver(land, (middle % side) + reach, (middle / side) + step)));
        if (arm.Count < ShortestArm || arm.Count * Jump < 3 * toBank)
        {
            return null;
        }
        foreach (var place in back.Keys.Where(place => Between(place, end) <= meeting))
        {
            var other = WayFrom(place, back);
            if (Between(other[^1], arm[^1]) > apart)
            {
                return ([.. Enumerable.Reverse(other), .. arm], true);
            }
        }
        return (arm, false);
    }

    private static List<int> WayFrom(int place, Dictionary<int, int> back)
    {
        List<int> way = [];
        for (; place >= 0; place = back[place])
        {
            way.Add(place);
        }
        return way;
    }

    private static bool IsRiver(Land land, int column, int row) =>
        column >= 0 && row >= 0 && column <= land.Columns && row <= land.Rows && land.GroundAt(column * Land.CellSize, row * Land.CellSize) == Ground.River;

    private static List<int> Walk(Land land, IEnumerable<int> from, out Dictionary<int, int> back)
    {
        var side = land.Columns + 1;
        List<int> places = [.. from];
        back = places.ToDictionary(place => place, _ => -1);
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

    // The way of an arm ends at one of the other arms, and a loop also begins at one.
    private static RiverTrace Finish(Land land, List<int> way, List<RiverTrace> others, bool isLoop)
    {
        const float outside = 0.045f;
        var side = land.Columns + 1;
        int WaterAt(int place) => land.CornerWater(place % side, place / side);
        var isUphill = WaterAt(way[0]) < WaterAt(way[^1]);
        if (isUphill)
        {
            way = [.. Enumerable.Reverse(way)];
        }
        var (joinsFirst, joinsLast) = (others.Count > 0 && (isUphill || isLoop), others.Count > 0 && (!isUphill || isLoop));
        List<Vector2> line = [.. way.Select(place => new Vector2(place % side, place / side) / land.Columns)];
        for (var i = 0; i < 3; i++)
        {
            line = Soft(line);
        }
        bool IsAtEdge(Vector2 place) => Vector2.Min(place, Vector2.One - place) is var room && MathF.Min(room.X, room.Y) < 0.015f;
        Vector2 Onward(int end, int before) => line[end] + (Vector2.Normalize(line[end] - line[before]) * outside);
        // In a delta, an arm can go from one mouth to another one.
        bool IsOpen(Vector2 end) => IsAtEdge(end) || IsNearSea(land, end);
        var comesFromOutside = !joinsFirst && IsOpen(line[0]);
        var near = Math.Min(8, line.Count - 1);
        var leaves = !joinsLast && IsOpen(line[^1]);
        if (leaves)
        {
            // The last piece leaves the land. The sea takes its color away.
            line.Add(Onward(line.Count - 1, line.Count - 1 - near));
        }
        if (comesFromOutside)
        {
            line.Insert(0, Onward(0, near));
        }

        // The other arm became soft, so its line is not on the cells of the land any more.
        Vector2 OnAnother(Vector2 end) => others.SelectMany(other => other.Line).MinBy(place => Vector2.DistanceSquared(place, end));
        if (joinsFirst)
        {
            line.Insert(0, OnAnother(line[0]));
        }
        if (joinsLast)
        {
            line.Add(OnAnother(line[^1]));
        }
        return new(line, !comesFromOutside && !joinsFirst, leaves || joinsLast, joinsLast);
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
