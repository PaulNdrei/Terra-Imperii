using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;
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
    private const int TreeWeight = 20;

    /// <summary>The same scale as the score: 2 metres of slope.</summary>
    private const int StoneWorth = 2_000;
    private const int StoneFar = 40;

    /// <summary>For each point of fertility. A city on poor soil starved.</summary>
    private const int SoilWorth = 60;

    /// <summary>
    /// The sum of the fertility of the free cells around the village. The poorest neighbor of 1,500 lands has 59,000 and
    /// grows to a small town. With much less, its fields have no room between the buildings. It does not count the rain, so
    /// a new dry map needs a look at the place of its neighbor.
    /// </summary>
    private const int LeastSoil = 50_000;
    private const int FarField = 44;

    // The walk between the cities, in cells of the straight line. A quarter of a day there and back.
    private const int Nearest = 85;
    private const int Wished = 120;

    /// <summary>One of the towns of its people. The same seed always gives the same one.</summary>
    public static string Name(PeopleKind people, ulong seed) => people.Towns[(int)(seed % (ulong)people.Towns.Count)];

    public static Position? Find(World world)
    {
        var land = Placement.TheLand(world);
        var start = Cell.Of(land.Start);
        var reach = new Terrain.Generation.Reach(land);
        var trees = new TreeCount(world, land);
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
                // A village inside a forest is hidden from the player, and its people have no place to build.
                var score = rise + (Math.Abs(apart - Wished) * 50) + (water / 100) + ((100 - Fertility(land, at)) * SoilWorth)
                    + (trees.Around(c, r) * TreeWeight);
                // With its own stone, the city has something to sell for many years.
                if (score - StoneWorth < bestScore && HasStone(land, reach, c, r))
                {
                    score -= StoneWorth;
                }
                if (score < bestScore && HasSoil(land, reach, trees, c, r))
                {
                    (best, bestScore) = (at, score);
                }
            }
        }
        return best;
    }

    // The number of trees in each square, from sums over the whole map.
    private sealed class TreeCount
    {
        private const int Open = 20;
        private readonly int[,] _sums;

        public TreeCount(World world, Land land)
        {
            _sums = new int[land.Rows + 1, land.Columns + 1];
            foreach (var (tree, _) in world.All<Tree>())
            {
                var cell = Cell.Of(world.Get<Position>(tree));
                _sums[cell.R + 1, cell.C + 1]++;
            }
            for (var r = 1; r <= land.Rows; r++)
            {
                for (var c = 1; c <= land.Columns; c++)
                {
                    _sums[r, c] += _sums[r - 1, c] + _sums[r, c - 1] - _sums[r - 1, c - 1];
                }
            }
        }

        public int Around(int column, int row, int far = Open)
        {
            var (top, left) = (row - far, column - far);
            var (bottom, right) = (row + far + 1, column + far + 1);
            return _sums[bottom, right] - _sums[top, right] - _sums[bottom, left] + _sums[top, left];
        }
    }

    // The mean of the land where the farms will be.
    private static int Fertility(Land land, Position middle)
    {
        var (sum, count) = (0, 0);
        for (var z = -40_000; z <= 40_000; z += 10_000)
        {
            for (var x = -40_000; x <= 40_000; x += 10_000)
            {
                sum += land.FertilityAt(middle.X + x, middle.Z + z);
                count++;
            }
        }
        return sum / count;
    }

    // The village takes the middle, so only the land around it counts. Every second cell in both ways stands for four.
    private static bool HasSoil(Land land, Terrain.Generation.Reach reach, TreeCount trees, int column, int row)
    {
        var soil = 0;
        for (var r = Math.Max(0, row - FarField); r <= Math.Min(land.Rows - 1, row + FarField); r += 2)
        {
            for (var c = Math.Max(0, column - FarField); c <= Math.Min(land.Columns - 1, column + FarField); c += 2)
            {
                var at = new Cell(c, r).Center;
                if (Math.Max(Math.Abs(c - column), Math.Abs(r - row)) > Side && reach.At(c, r) && trees.Around(c, r, 0) == 0
                    && land.FertilityAt(at.X, at.Z) is >= Farming.Farms.LeastFertility and var fertility)
                {
                    soil += 4 * fertility;
                }
            }
        }
        return soil >= LeastSoil;
    }

    private static bool HasStone(Land land, Terrain.Generation.Reach reach, int column, int row)
    {
        var stones = 0;
        for (var r = Math.Max(0, row - StoneFar); r <= Math.Min(land.Rows - 1, row + StoneFar); r += Spacing)
        {
            for (var c = Math.Max(0, column - StoneFar); c <= Math.Min(land.Columns - 1, column + StoneFar); c += Spacing)
            {
                stones += reach.At(c, r) && land.GroundAt(c * Land.CellSize, r * Land.CellSize) == Ground.Stone ? 1 : 0;
            }
        }
        return stones >= 4;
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
