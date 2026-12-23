using Terra.Sim.Core;
using Terra.Sim.Terrain;
using Xunit;

namespace Terra.Sim.Tests.Terrain;

public sealed class WalkingTests
{
    public static TheoryData<ulong> Seeds => RiverTests.Seeds;

    // The steeper of the two triangles of a cell, in percent.
    private static double Slope(Land land, int c, int r)
    {
        var northWest = land.CornerHeight(c, r);
        var northEast = land.CornerHeight(c + 1, r);
        var southWest = land.CornerHeight(c, r + 1);
        var southEast = land.CornerHeight(c + 1, r + 1);
        var first = double.Hypot(northEast - northWest, southWest - northWest);
        var second = double.Hypot(southEast - southWest, southEast - northEast);
        return Math.Max(first, second) * 100 / Land.CellSize;
    }

    // The depth of the water at the shallowest and at the deepest corner of a cell.
    private static (int Low, int High) Depth(Land land, int c, int r)
    {
        var depths = Enumerable.Range(0, 4).Select(i =>
        {
            var (column, row) = (c + (i % 2), r + (i / 2));
            var water = land.CornerWater(column, row);
            return water == Land.NoWater ? 0 : Math.Max(0, water - land.CornerHeight(column, row));
        }).ToArray();
        return (depths.Min(), depths.Max());
    }

    private static IEnumerable<(int C, int R)> Cells(Land land) =>
        from r in Enumerable.Range(0, land.Rows)
        from c in Enumerable.Range(0, land.Columns)
        select (c, r);

    [Theory]
    [MemberData(nameof(Seeds))]
    public void A_walker_cannot_cross_a_cell_with_a_steep_triangle(ulong seed)
    {
        var land = Lands.Of(seed);
        var steep = Cells(land).Where(at => Slope(land, at.C, at.R) > 60).ToArray();
        Assert.NotEmpty(steep);
        Assert.DoesNotContain(steep, at => land.StepCost(at.C, at.R) > 0);
    }

    [Fact]
    public void A_walker_wades_through_a_ford_and_not_through_deep_water()
    {
        var land = Lands.Of(1);
        var deep = Cells(land).Where(at => Depth(land, at.C, at.R).Low > 600).ToArray();
        // In the middle of a ford the water is 30 cm deep.
        var ford = Cells(land)
            .Where(at => Depth(land, at.C, at.R) is { Low: > 200, High: <= 300 } && Slope(land, at.C, at.R) < 30)
            .ToArray();
        Assert.NotEmpty(deep);
        Assert.NotEmpty(ford);
        Assert.DoesNotContain(deep, at => land.StepCost(at.C, at.R) > 0);
        Assert.DoesNotContain(ford, at => land.StepCost(at.C, at.R) == 0);
    }

    [Theory]
    [MemberData(nameof(Seeds))]
    public void Each_tree_and_outcrop_stands_where_a_walker_from_the_start_can_come(ulong seed) =>
        AllCanBeReached(Lands.World(seed));

    internal static void AllCanBeReached(World world)
    {
        var land = world.All<Land>().Single().Component;
        var reached = SettlementTests.Walkable(land);
        var cut = world.All<Position>().Select(item => item.Component).Where(at =>
        {
            var (c, r) = (at.X / Land.CellSize, at.Z / Land.CellSize);
            return !Enumerable.Range(0, 9).Any(i =>
            {
                var (column, row) = (c + (i % 3) - 1, r + (i / 3) - 1);
                return column >= 0 && row >= 0 && column < land.Columns && row < land.Rows && reached[column, row];
            });
        });
        Assert.Empty(cut);
    }
}
