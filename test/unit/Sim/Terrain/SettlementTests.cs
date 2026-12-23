using Terra.Sim.Core;
using Terra.Sim.Terrain;
using Xunit;

namespace Terra.Sim.Tests.Terrain;

// What the first settlers find.
public sealed class SettlementTests
{
    private static (int C, int R) Cell(Position at) => (at.X / Land.CellSize, at.Z / Land.CellSize);

    internal static bool[,] Walkable(Land land)
    {
        var reached = new bool[land.Columns, land.Rows];
        var open = new Stack<(int C, int R)>([Cell(land.Start)]);
        while (open.TryPop(out var at))
        {
            if (at.C < 0 || at.R < 0 || at.C >= land.Columns || at.R >= land.Rows || reached[at.C, at.R] || land.StepCost(at.C, at.R) == 0)
            {
                continue;
            }
            reached[at.C, at.R] = true;
            open.Push((at.C + 1, at.R));
            open.Push((at.C - 1, at.R));
            open.Push((at.C, at.R + 1));
            open.Push((at.C, at.R - 1));
        }
        return reached;
    }

    [Fact]
    public void A_walker_from_the_start_reaches_stone_forest_and_the_other_side_of_the_river()
    {
        var bad = Enumerable.Range(1, 20).AsParallel().AsOrdered().Select(seed =>
        {
            var land = Lands.Of((ulong)seed);
            var reached = Walkable(land);
            var stone = Lands.Corners(land).Any(at =>
                at.C < land.Columns && at.R < land.Rows && reached[at.C, at.R]
                && land.GroundAt(at.C * Land.CellSize, at.R * Land.CellSize) == Ground.Stone);
            var trees = Lands.World((ulong)seed).All<Position>().Count(item =>
                Lands.World((ulong)seed).TryGet<Tree>(item.Entity, out _) && reached[Cell(item.Component).C, Cell(item.Component).R]);
            var north = false;
            var south = false;
            for (var c = 100; c < land.Columns; c += 8)
            {
                var river = Enumerable.Range(0, land.Rows).Where(r => Lands.IsRiver(land, c, r)).ToArray();
                if (river.Length == 0)
                {
                    continue;
                }
                north |= river[0] >= 4 && reached[c, river[0] - 4];
                south |= river[^1] + 4 < land.Rows && reached[c, river[^1] + 4];
            }
            return stone && trees > 500 && north && south ? "" : $"seed {seed}: stone {stone}, trees {trees}, north {north}, south {south}";
        });
        Assert.Empty(bad.Where(text => text.Length > 0));
    }

    [Fact]
    public void The_start_is_flat_dry_and_near_fresh_water()
    {
        for (ulong seed = 1; seed <= 20; seed++)
        {
            var land = Lands.Of(seed);
            var start = land.Start;
            var (low, high) = land.HeightRange(start.X - 20_000, start.Z - 20_000, 40_000, 40_000);
            Assert.InRange(high - low, 0, 4_000);
            Assert.Equal(Ground.Grass, land.GroundAt(start.X, start.Z));
            Assert.InRange(land.FreshWaterDistance(start.X, start.Z), 40_000, 120_000);
        }
    }

    [Theory]
    [InlineData(1UL)]
    [InlineData(3UL)]
    public void No_tree_stands_in_water_on_stone_on_sand_or_at_the_start(ulong seed)
    {
        var world = Lands.World(seed);
        var land = Lands.Of(seed);
        foreach (var (entity, tree) in world.All<Tree>())
        {
            var at = world.Get<Position>(entity);
            Assert.Equal(Ground.Grass, land.GroundAt(at.X, at.Z));
            long dx = at.X - land.Start.X;
            long dz = at.Z - land.Start.Z;
            Assert.True((dx * dx) + (dz * dz) >= 40_000L * 40_000);
            Assert.InRange(tree.SizePermille, 700, 1300);
            Assert.InRange(tree.Turn, 0, 359);
        }
    }

    [Fact]
    public void Each_stone_outcrop_stands_on_stone()
    {
        var world = Lands.World(1);
        foreach (var (entity, _) in world.All<StoneOutcrop>())
        {
            var at = world.Get<Position>(entity);
            Assert.Equal(Ground.Stone, Lands.Of(1).GroundAt(at.X, at.Z));
        }
    }

    [Fact]
    public void Steep_ground_is_less_fertile_than_flat_ground()
    {
        var land = Lands.Of(1);
        var grass = Lands.Corners(land)
            .Where(at => at.C > 0 && at.R > 0 && at.C < land.Columns && at.R < land.Rows)
            .Where(at => land.GroundAt(at.C * Land.CellSize, at.R * Land.CellSize) == Ground.Grass)
            .Select(at =>
            {
                var (x, z) = (at.C * Land.CellSize, at.R * Land.CellSize);
                var slope = double.Hypot(
                    land.CornerHeight(at.C + 1, at.R) - land.CornerHeight(at.C - 1, at.R),
                    land.CornerHeight(at.C, at.R + 1) - land.CornerHeight(at.C, at.R - 1)) * 100 / (2 * Land.CellSize);
                // What the fresh water alone would give.
                var wet = Math.Max(0, 100 - (land.FreshWaterDistance(x, z) / 3000));
                return (Slope: slope, Wet: wet, Fertility: land.FertilityAt(x, z));
            })
            .ToArray();
        var flat = grass.Where(at => at.Slope < 1).ToArray();
        var steep = grass.Where(at => at.Slope >= 20 && at.Wet > 40).ToArray();
        Assert.NotEmpty(flat);
        Assert.NotEmpty(steep);
        Assert.All(flat, at => Assert.InRange(at.Wet - at.Fertility, 0, 2));
        Assert.All(steep, at => Assert.InRange(at.Wet - at.Fertility, 40, 100));
    }

    [Fact]
    public void The_ground_is_less_fertile_far_from_fresh_water_and_the_sea_does_not_count()
    {
        var land = Lands.Of(1);
        var grass = Lands.Corners(land)
            .Select(at => (X: at.C * Land.CellSize, Z: at.R * Land.CellSize))
            .Where(at => land.GroundAt(at.X, at.Z) == Ground.Grass)
            .Select(at => (Fertility: land.FertilityAt(at.X, at.Z), Water: land.FreshWaterDistance(at.X, at.Z), at.X))
            .ToArray();
        Assert.All(grass, at => Assert.InRange(at.Fertility, 0, Math.Max(0, 100 - (at.Water / 3000))));
        var near = grass.Where(at => at.Water < 30_000).Average(at => at.Fertility);
        var far = grass.Where(at => at.Water > 150_000).Average(at => at.Fertility);
        Assert.True(near > far + 30, $"near {near}, far {far}");
        // The coast far from the river is far from fresh water, although the sea is next to it.
        Assert.Contains(grass, at => at.X < 250_000 && at.Water > 150_000);
    }
}
