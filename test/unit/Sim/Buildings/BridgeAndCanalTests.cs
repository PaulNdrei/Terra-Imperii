using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Orders;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;
using Terra.Sim.Water;
using Xunit;

namespace Terra.Sim.Tests.Buildings;

public sealed class BridgeAndCanalTests
{
    private const int Row = 20;

    // The river has the columns 29 to 33, so a bridge stands on 28 to 34, and people come on it from 27 and 35.
    private static SmallTown WithRiver() => new(ground: (c, _) => c is >= 30 and < 34 ? Ground.River : Ground.Grass);

    private static Building Planned(SmallTown town) => Crossings.Plan(town.World, BuildingType.Footbridge, new(26, Row), 1);

    private static CellList Along(int from, int to, int row) => new(Enumerable.Range(from, to - from + 1).Select(c => new Cell(c, row)));

    [Theory]
    [InlineData(27, Refusal.NoWayIn)]
    [InlineData(28, Refusal.SomethingInTheWay)]
    public void A_bridge_does_not_end_at_a_canal(int column, Refusal reason)
    {
        var town = WithRiver();
        Canals.Found(town.World, new([new(column, Row)]), true, 0);
        Assert.Equal(reason, Placement.Check(town.World, Planned(town), Ownership.FirstCity));
    }

    [Fact]
    public void A_canal_goes_around_the_end_of_a_bridge()
    {
        var town = WithRiver();
        var bridge = Construction.Found(town.World, Planned(town), true);
        var taken = town.World.Get<Building>(bridge).Cells().Concat(Crossings.Mouths(town.World.Get<Building>(bridge))).ToHashSet();
        Assert.NotEqual(Refusal.None, Canals.Check(town.World, Along(24, 28, Row)));
        var way = CanalRoute.Between(town.World, new(29, Row), new(18, Row))!;
        Assert.DoesNotContain(way, taken.Contains);
        Assert.Equal(Refusal.None, Canals.Check(town.World, way));
        Canals.Found(town.World, way, true, 0);
        Assert.True(new Ways().IsOpen(town.World, new(27, Row), new(28, Row)));
        Assert.True(new Ways().IsOpen(town.World, new(30, Row), new(31, Row)));
    }

    [Fact]
    public void People_wade_through_a_canal_and_then_cross_the_bridge()
    {
        var town = WithRiver();
        Construction.Found(town.World, Planned(town), true);
        Canals.Found(town.World, new(Enumerable.Range(0, 40).Select(r => new Cell(24, r))), true, 0);
        var ways = new Ways();
        for (var c = 22; c < 37; c++)
        {
            Assert.True(ways.IsOpen(town.World, new(c, Row), new(c + 1, Row)), $"column {c}");
        }
    }
}
