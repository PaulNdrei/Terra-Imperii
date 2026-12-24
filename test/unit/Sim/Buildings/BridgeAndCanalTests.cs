using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Goods;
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
    public void A_house_and_a_bridge_do_not_share_the_ground_of_a_door()
    {
        // The door of this hut opens to the south, on the first cell of the bridge.
        var plan = Planned(WithRiver());
        var door = new Building(BuildingType.Hut, 0, 0, 0).Entrance;
        var hut = new Building(BuildingType.Hut, 28 - door.C, Row - door.R, 0);
        var first = WithRiver();
        first.Building(hut.Type, hut.Column, hut.Row);
        Assert.Equal(Refusal.BlocksAnEntrance, Placement.Check(first.World, plan, Ownership.FirstCity));
    }

    [Fact]
    public void A_bridge_gives_the_stone_of_its_road_back_and_never_takes_a_road_of_others()
    {
        var town = WithRiver();
        var road = Construction.Found(town.World, new(BuildingType.Road, 28, Row, 0), false);
        town.World.Set(road, new Stock(Amounts.Of((Good.Stone, 1))));
        Assert.Equal(Refusal.None, Placement.Check(town.World, Planned(town), Ownership.FirstCity));
        Construction.Found(town.World, Planned(town), true);
        Assert.False(town.World.Has<Building>(road));
        Assert.Equal(1, town.Total(Good.Stone));

        var other = WithRiver();
        Construction.Found(other.World, new(BuildingType.Road, 28, Row, 0), true, 7);
        Assert.Equal(Refusal.SomethingInTheWay, Placement.Check(other.World, Planned(other), Ownership.FirstCity));
    }

    [Fact]
    public void Nobody_takes_a_bridge_down_from_above_the_water()
    {
        var town = WithRiver();
        var bridge = Construction.Found(town.World, Planned(town), true);
        Assert.False(Reach.Inside(town.World, SmallTown.At(31, Row), bridge));
        Assert.False(Reach.At(town.World, SmallTown.At(31, Row), bridge));
        Assert.True(Reach.Inside(town.World, SmallTown.At(28, Row), bridge));
        town.Person(31, Row);
        town.Order(new Demolish(bridge.Id));
        town.Until(() => !town.World.Has<Building>(bridge), 9_000);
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
