using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Orders;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;
using Terra.Sim.Water;
using Xunit;

namespace Terra.Sim.Tests.Water;

public sealed class CanalTests
{
    // The river at the west edge has its surface at 4.9 m, and the ground is at 5 m. A test makes hills.
    private static SmallTown Town(Func<int, int, int>? height = null) => new(64, (c, _) => c < 4 ? Ground.River : Ground.Grass, height);

    private static CellList Row(int from, int to, int row) => new(Enumerable.Range(from, to - from + 1).Select(c => new Cell(c, row)));

    private static Channel At(SmallTown town, int c, int r) =>
        town.World.Get<Channel>(town.World.All<Building>().Single(item => item.Component.Type == BuildingType.Canal && item.Component.Entrance == new Cell(c, r)).Entity);

    [Fact]
    public void People_dig_a_canal_with_no_goods_and_then_the_water_comes()
    {
        var town = Town();
        town.Person(12, 12);
        town.Order(new PlaceCanal(Row(4, 7, 10)));
        town.Run(2);
        Assert.Equal(4, town.World.All<Site>().Count);
        town.Until(() => town.World.All<Site>().Count == 0, 3_000);
        town.Run(1);
        Assert.Equal(4, town.World.All<Channel>().Count(item => item.Component.HasWater));
    }

    [Fact]
    public void A_canal_must_begin_at_water_and_the_water_never_climbs()
    {
        var town = Town((c, _) => 5_000 + Math.Clamp((c - 30) * 500, 0, 3_000));
        Assert.Equal(Refusal.None, Canals.Check(town.World, Row(4, 20, 10)));
        Assert.Equal(Refusal.CanalNeedsWater, Canals.Check(town.World, Row(10, 20, 10)));
        Assert.Equal(Refusal.WaterCannotClimb, Canals.Check(town.World, Row(4, 40, 10)));

        // It can also begin at another canal, but a gap stops the water.
        town.Order(new PlaceCanal(Row(4, 9, 10)));
        town.Run(1);
        Assert.Equal(Refusal.None, Canals.Check(town.World, Row(10, 20, 10)));
        Assert.Equal(Refusal.CanalNeedsWater, Canals.Check(town.World, Row(11, 20, 10)));
        Assert.Equal(Refusal.SomethingInTheWay, Canals.Check(town.World, Row(4, 9, 10)));
        town.Order(new PlaceCanal(Row(4, 40, 20)));
        town.Run(1);
        Assert.Equal(Refusal.WaterCannotClimb, town.World.All<RefusedOrder>().Single().Component.Reason);
    }

    [Fact]
    public void The_water_goes_down_and_stays_down()
    {
        var town = Town((c, _) => c < 12 ? 5_000 : c < 20 ? 4_300 : 5_000);
        Canals.Found(town.World, Row(4, 30, 10), true, 0);
        town.Run(1);
        Assert.Equal(4_800, At(town, 6, 10).Level);
        Assert.Equal(4_100, At(town, 15, 10).Level);
        Assert.Equal(4_100, At(town, 28, 10).Level);
    }

    [Fact]
    public void A_canal_runs_dry_behind_a_part_that_goes_away()
    {
        var town = Town();
        Canals.Found(town.World, Row(4, 20, 10), true, 0);
        town.Run(1);
        Assert.True(At(town, 20, 10).HasWater);
        town.World.Destroy(town.World.All<Building>().Single(item => item.Component.Entrance == new Cell(9, 10)).Entity);
        town.Run(1);
        Assert.True(At(town, 8, 10).HasWater);
        Assert.False(At(town, 10, 10).HasWater);
        Assert.False(At(town, 20, 10).HasWater);
    }

    [Fact]
    public void People_wade_slowly_through_a_canal_and_a_road_over_it_is_a_bridge()
    {
        var town = Town();
        Canals.Found(town.World, Row(4, 20, 10), true, 0);
        var ways = new Ways();
        ways.Refresh(town.World);
        Assert.InRange(ways.Cost(town.World, new(12, 10)), 20, CostMap.Highest);
        town.Building(BuildingType.Road, 12, 10);
        ways.Refresh(town.World);
        Assert.InRange(ways.Cost(town.World, new(12, 10)), 1, 9);

        // The canal can come second too.
        town.Building(BuildingType.Road, 12, 20);
        Assert.Equal(Refusal.None, Canals.Check(town.World, Row(4, 20, 20)));
        Canals.Found(town.World, Row(4, 20, 20), true, 0);
        ways.Refresh(town.World);
        Assert.InRange(ways.Cost(town.World, new(12, 20)), 1, 9);
    }

    [Fact]
    public void No_door_opens_into_a_canal()
    {
        var town = Town();
        town.Building(BuildingType.Hut, 10, 6);
        Assert.Equal(Refusal.BlocksAnEntrance, Canals.Check(town.World, Row(4, 20, 9)));
        Canals.Found(town.World, Row(4, 40, 20), true, 0);
        Assert.Equal(Refusal.NoWayIn, Placement.Check(town.World, new(BuildingType.Hut, 30, 17, 0), Ownership.FirstCity));
        Assert.Equal(Refusal.SomethingInTheWay, Placement.Check(town.World, new(BuildingType.Hut, 30, 18, 0), Ownership.FirstCity));
    }

    [Fact]
    public void The_route_goes_around_a_house_and_from_both_ends()
    {
        var town = Town();
        town.Building(BuildingType.Store, 14, 8);
        var way = CanalRoute.Between(town.World, new(1, 10), new(30, 10))!;
        Assert.Equal(new Cell(30, 10), way[^1]);
        Assert.NotNull(Canals.RiverBeside(town.World.All<Land>()[0].Component, way[0]));
        Assert.Equal(Refusal.None, Canals.Check(town.World, way));
        Assert.Equal(way.Count, CanalRoute.Between(town.World, new(30, 10), new(1, 10))!.Count);
        Assert.Null(CanalRoute.Between(town.World, new(30, 10), new(40, 10)));
    }

    [Fact]
    public void The_route_goes_around_a_dip_when_the_ground_behind_it_is_high()
    {
        // The straight way loses its height in the dip, and then the last part is too high.
        var town = Town((c, r) => c is > 10 and < 16 && r is > 6 and < 14 ? 4_000 : 5_000 + Math.Clamp((c - 30) * 400, 0, 1_500));
        var way = CanalRoute.Between(town.World, new(4, 10), new(36, 10))!;
        Assert.Equal(Refusal.None, Canals.Check(town.World, way));
        Assert.DoesNotContain(new Cell(13, 10), way);
    }

    [Fact]
    public void The_new_part_of_a_route_leaves_the_old_canal_alone()
    {
        var town = Town();
        Canals.Found(town.World, Row(4, 20, 10), true, 0);
        var way = CanalRoute.Between(town.World, new(12, 10), new(12, 18))!;
        Assert.Equal(8, way.Count);
        Assert.Equal(new Cell(12, 11), way[0]);
    }
}
