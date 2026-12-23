using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Terrain;
using Terra.Sim.Terrain.Generation;

namespace Terra.Sim.Cities;

/// <summary>Finds the place of a second city: flat grass near fresh water, not too near and not too far.</summary>
internal static class NeighborSite
{
    private const int Spacing = 4;
    private const int Margin = 28;
    private const int Side = 9;

    // The walk between the cities, in cells of the straight line. A quarter of a day there and back.
    private const int Nearest = 85;
    private const int Wished = 120;

    // Towns that were neighbors of Rome.
    private static readonly string[] Names = ["Gabii", "Tibur", "Veii", "Falerii", "Praeneste", "Lavinium", "Ardea", "Caere"];

    public static string Name(ulong seed) => Names[(int)(seed % (ulong)Names.Length)];

    public static Position? Find(World world)
    {
        var land = Placement.TheLand(world);
        var start = Cell.Of(land.Start);
        var reach = new Terrain.Generation.Reach(land);
        Position? best = null;
        var bestScore = long.MaxValue;
        for (var r = Margin; r < land.Rows - Margin; r += Spacing)
        {
            for (var c = Margin; c < land.Columns - Margin; c += Spacing)
            {
                var apart = WholeMath.Root(((long)(c - start.C) * (c - start.C)) + ((long)(r - start.R) * (r - start.R)));
                var at = new Cell(c, r).Center;
                var water = land.FreshWaterDistance(at.X, at.Z);
                if (apart < Nearest || !reach.At(c, r) || water is < 24_000 or > 220_000 || Rise(land, c, r) is not { } rise)
                {
                    continue;
                }
                // In millimetres of height: a cell farther away is worth 5 centimetres of slope.
                var score = rise + (Math.Abs(apart - Wished) * 50) + (water / 100);
                if (score < bestScore)
                {
                    (best, bestScore) = (at, score);
                }
            }
        }
        return best;
    }

    // The difference of height in the square, or null when it is not all grass.
    private static int? Rise(Land land, int column, int row)
    {
        var (low, high) = (int.MaxValue, int.MinValue);
        for (var r = row - Side; r <= row + Side; r++)
        {
            for (var c = column - Side; c <= column + Side; c++)
            {
                if (land.StepCost(c, r) == 0 || land.GroundAt(c * Land.CellSize, r * Land.CellSize) != Ground.Grass)
                {
                    return null;
                }
                (low, high) = (Math.Min(low, land.CornerHeight(c, r)), Math.Max(high, land.CornerHeight(c, r)));
            }
        }
        return high - low;
    }
}
