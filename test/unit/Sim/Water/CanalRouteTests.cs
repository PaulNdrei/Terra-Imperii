using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Farming;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using Terra.Sim.Water;
using Xunit;

namespace Terra.Sim.Tests.Water;

public sealed class CanalRouteTests
{
    private static readonly Climate Desert = new(20, 10, 20, 20, 0, 1);

    private static SmallTown Town(Func<int, int, int>? height = null, Climate? climate = null) =>
        new(80, (c, _) => c < 4 ? Ground.River : Ground.Grass, height, climate: climate);

    private static CellList Row(int from, int to, int row) => new(Enumerable.Range(from, to - from + 1).Select(c => new Cell(c, row)));

    // A canal that lost one cell, so its end is dry.
    private static SmallTown Broken(int to, Climate? climate = null)
    {
        var town = Town(climate: climate);
        Canals.Found(town.World, Row(4, to, 10), true, 0);
        town.World.Destroy(town.World.All<Building>().Single(item => item.Component.Entrance == new Cell(9, 10)).Entity);
        return town;
    }

    [Theory]
    [InlineData(1, 20, 1)]
    [InlineData(8, 30, 11)]
    [InlineData(8, 20, 1)]
    public void A_route_brings_the_water_back_to_a_dry_canal(int from, int to, int count)
    {
        var town = Broken(20);
        var way = CanalRoute.Between(town.World, new(from, 10), new(to, 10))!;
        Assert.Equal((new Cell(9, 10), count), (way[0], way.Count));
        Assert.Equal(Refusal.None, Canals.Check(town.World, way));
    }

    [Fact]
    public void A_route_through_a_lower_canal_keeps_the_part_that_brings_the_higher_water()
    {
        // The old canal goes through a dip, so its water is too low for the ground in the east.
        var town = Town((c, r) => c is > 10 and < 20 && r < 8 ? 4_000 : 5_000 + Math.Clamp((c - 30) * 400, 0, 1_500));
        Canals.Found(town.World, new([.. Row(4, 25, 4), .. Enumerable.Range(5, 16).Select(r => new Cell(25, r))]), true, 0);
        var way = CanalRoute.Between(town.World, new(4, 14), new(36, 14))!;
        Assert.Equal(new Cell(4, 14), way[0]);
        Assert.DoesNotContain(new Cell(25, 14), way);
        Assert.Equal(Refusal.None, Canals.Check(town.World, way));
    }

    [Fact]
    public void A_route_branches_from_an_old_canal_and_not_beside_it()
    {
        // The old canal goes three cells to the north first, so the way along it looks longer in the beginning.
        var town = Town();
        Canals.Found(town.World, new([.. Enumerable.Range(17, 4).Reverse().Select(r => new Cell(4, r)), .. Row(5, 30, 17)]), true, 0);
        Assert.Equal(13, CanalRoute.Between(town.World, new(4, 20), new(30, 30))!.Count);
    }

    [Fact]
    public void A_canal_that_goes_away_brings_no_water_to_a_new_one()
    {
        var town = Town();
        Canals.Found(town.World, Row(4, 20, 10), true, 0);
        Assert.Equal(Refusal.None, Canals.Check(town.World, Row(21, 30, 10)));
        var gone = town.World.All<Building>().Single(item => item.Component.Entrance == new Cell(12, 10)).Entity;
        town.World.Set(gone, new Demolition(0, null));
        Assert.Equal(Refusal.CanalNeedsWater, Canals.Check(town.World, Row(21, 30, 10)));
        Assert.Equal(Refusal.SomethingInTheWay, Canals.Check(town.World, Row(12, 12, 10)));
        var way = CanalRoute.Between(town.World, new(11, 10), new(30, 10))!;
        Assert.DoesNotContain(new Cell(12, 10), way);
        Assert.Equal(Refusal.None, Canals.Check(town.World, way));
    }

    [Fact]
    public void A_dry_field_behind_a_broken_canal_gets_its_water_back()
    {
        var town = Broken(48, Desert);
        town.Farm(50, 4, 30);
        var way = CanalRoute.ToDryFields(town.World, Ownership.FirstCity).First();
        Assert.Contains(new Cell(9, 10), way);
        Assert.Equal(Refusal.None, Canals.Check(town.World, way));
    }

    [Fact]
    public void A_field_that_no_water_can_reach_costs_little_to_find_out()
    {
        // The field is on a hill. The search begins at the field, and it ends where the ground goes down.
        var town = Town((c, _) => 5_000 + Math.Clamp((c - 40) * 700, 0, 7_000), Desert);
        town.Farm(60, 20, 30);
        var before = GC.GetAllocatedBytesForCurrentThread();
        Assert.Empty(CanalRoute.ToDryFields(town.World, Ownership.FirstCity));
        Assert.InRange(GC.GetAllocatedBytesForCurrentThread() - before, 0, 3_000_000);
    }

    [Fact]
    public void A_way_to_a_field_goes_around_the_land_that_the_city_may_not_use()
    {
        var town = Town(climate: Desert);
        town.Farm(50, 20, 30);
        var straight = CanalRoute.ToDryFields(town.World, Ownership.FirstCity).First();
        var middle = straight[straight.Count / 2];
        bool MayUse(Cell cell) => Math.Abs(cell.C - middle.C) > 3 || Math.Abs(cell.R - middle.R) > 3;
        var around = CanalRoute.ToDryFields(town.World, Ownership.FirstCity, MayUse).First();
        Assert.All(around, cell => Assert.True(MayUse(cell)));
        Assert.Equal(Refusal.None, Canals.Check(town.World, around));
    }

    [Fact]
    public void A_canal_with_too_many_cells_is_refused_before_the_order()
    {
        var town = new SmallTown(240, (c, _) => c < 4 ? Ground.River : Ground.Grass);
        Assert.Equal(Refusal.None, Canals.Check(town.World, Row(4, 3 + PlaceCanal.MostCells, 10)));
        Assert.Equal(Refusal.TooLarge, Canals.Check(town.World, Row(4, 4 + PlaceCanal.MostCells, 10)));
    }
}
