using System.Numerics;
using Terra.Sim.Terrain;

namespace Terra.Play.Maps;

/// <summary>A low place of the river, where people walk through the water. All lengths are in metres, and Y goes south.</summary>
/// <param name="Middle">The middle of the river at this place.</param>
/// <param name="Across">The direction from one bank to the other one. It is 1 long.</param>
/// <param name="Reach">From the middle to each bank.</param>
/// <param name="Along">From the middle to the deep water, up and down the river.</param>
public readonly record struct Ford(Vector2 Middle, Vector2 Across, float Reach, float Along)
{
    /// <summary>The line of the river here. It does not say which end is lower.</summary>
    public Vector2 River => new(-Across.Y, Across.X);

    /// <summary>A place as the ford sees it: X goes across the river, and Y goes along it.</summary>
    public Vector2 From(Vector2 place) => new(Vector2.Dot(place - Middle, Across), Vector2.Dot(place - Middle, River));

    /// <summary>The place of the map for a place of the ford.</summary>
    public Vector2 At(float across, float along) => Middle + (Across * across) + (River * along);

    /// <summary>The place is in the ford, or this near to it.</summary>
    public bool Holds(Vector2 place, float beside = 0) =>
        From(place) is var at && MathF.Abs(at.X) <= Reach + beside && MathF.Abs(at.Y) <= Along + beside;
}

/// <summary>
/// Finds the fords in the shape of the land. The rules have no list of them: they only let people walk where the water is
/// low. So a river of any map has its fords here, and a saved game too.
/// </summary>
public static class Fords
{
    // The middle of the river is 1.5 m deep, but 0.3 m at a ford.
    private const float LowWater = 0.4f;
    private const float Cell = Land.CellSize / 1000f;

    // The bed goes down from each bank, so one low corner is no ford.
    private const int Smallest = 6;
    private const float Farthest = 14;
    private const float Step = 0.25f;

    public static List<Ford> Of(Land land)
    {
        var seen = new HashSet<(int C, int R)>();
        List<Ford> fords = [];
        for (var r = 0; r <= land.Rows; r++)
        {
            for (var c = 0; c <= land.Columns; c++)
            {
                if (IsLow(land, c, r) && !seen.Contains((c, r)) && Group(land, (c, r), seen) is { Count: >= Smallest } group)
                {
                    fords.Add(Measure(land, group.Aggregate(Vector2.Zero, (sum, at) => sum + new Vector2(at.C, at.R)) * Cell / group.Count));
                }
            }
        }
        return fords;
    }

    // The water over a place, in metres. It is negative on dry ground.
    private static float WaterAt(Land land, Vector2 place)
    {
        var (c, r) = ((int)MathF.Floor(place.X / Cell), (int)MathF.Floor(place.Y / Cell));
        var (east, south) = ((place.X / Cell) - c, (place.Y / Cell) - r);
        return float.Lerp(
            float.Lerp(Water(land, c, r), Water(land, c + 1, r), east),
            float.Lerp(Water(land, c, r + 1), Water(land, c + 1, r + 1), east),
            south);
    }

    private static float Water(Land land, int c, int r) =>
        land.CornerWater(c, r) is var water && water == Land.NoWater ? -1 : (water - land.CornerHeight(c, r)) / 1000f;

    // Low water at the bank is no ford, so the corners around must be wet too.
    private static bool IsLow(Land land, int c, int r) =>
        land.GroundAt(c * Land.CellSize, r * Land.CellSize) == Ground.River && Water(land, c, r) < LowWater
        && Water(land, c - 1, r) > 0 && Water(land, c + 1, r) > 0 && Water(land, c, r - 1) > 0 && Water(land, c, r + 1) > 0;

    private static List<(int C, int R)> Group(Land land, (int C, int R) first, HashSet<(int C, int R)> seen)
    {
        List<(int C, int R)> group = [first];
        seen.Add(first);
        for (var i = 0; i < group.Count; i++)
        {
            for (var side = 0; side < 9; side++)
            {
                var next = (C: group[i].C + (side % 3) - 1, R: group[i].R + (side / 3) - 1);
                if (next.C >= 0 && next.R >= 0 && next.C <= land.Columns && next.R <= land.Rows && IsLow(land, next.C, next.R) && seen.Add(next))
                {
                    group.Add(next);
                }
            }
        }
        return group;
    }

    // The shortest line from bank to bank goes straight across the river.
    private static Ford Measure(Land land, Vector2 middle)
    {
        const int ways = 48;
        var best = (Width: float.MaxValue, Way: Vector2.UnitX, Move: 0f);
        for (var i = 0; i < ways; i++)
        {
            var way = new Vector2(MathF.Cos(i * MathF.PI / ways), MathF.Sin(i * MathF.PI / ways));
            var (before, after) = (Until(land, middle, -way, water => water <= 0), Until(land, middle, way, water => water <= 0));
            if (before + after < best.Width)
            {
                best = (before + after, way, (after - before) / 2);
            }
        }
        var ford = new Ford(middle + (best.Way * best.Move), best.Way, best.Width / 2, 0);
        float Deep(Vector2 way) => Until(land, ford.Middle, way, water => water > LowWater);
        return ford with { Along = (Deep(ford.River) + Deep(-ford.River)) / 2 };
    }

    private static float Until(Land land, Vector2 from, Vector2 way, Func<float, bool> isEnd)
    {
        var far = 0f;
        while (far < Farthest && !isEnd(WaterAt(land, from + (way * far))))
        {
            far += Step;
        }
        return far;
    }
}
