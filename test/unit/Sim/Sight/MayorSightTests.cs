using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Orders;
using Terra.Sim.Sight;
using Terra.Sim.Terrain;
using Terra.Sim.Tests.Cities;
using Terra.Sim.Tests.Living;
using Xunit;

namespace Terra.Sim.Tests.Sight;

// The neighbor plays by its own view, and never by ours.
public sealed class MayorSightTests
{
    private const int Ours = Ownership.FirstCity;
    // It thinks often and forgets nothing, so the tests are short.
    private static readonly Leadership Busy = new(RivalSkill.VeryHard);
    private static readonly Vision Explore = new(IsMapKnown: false, HasFog: true);

    private static Entity? Find(SmallTown town, int city, BuildingType type) =>
        Ownership.All<Building>(town.World, city).Where(item => item.Component.Type == type).Select(item => (Entity?)item.Entity).FirstOrDefault();

    [Fact]
    public void The_mayor_builds_on_land_that_only_the_own_city_knows()
    {
        var (town, city, _, _) = Neighbors.Two([], [(Good.Wood, 60), (Good.Stone, 40), (Good.Tool, 9), (Good.Bread, 60)]);
        town.Tree(80, 80);
        town.World.Set(new Entity(city), Busy);
        Sights.Begin(town.World, Explore);
        foreach (var type in (BuildingType[])[BuildingType.WoodCamp, BuildingType.Farm])
        {
            town.Until(() => Find(town, city, type) != null, 6_000);
            var middle = town.World.Get<Building>(Find(town, city, type)!.Value).Middle;
            Assert.Equal((View.Unknown, View.Seen), (Sights.Of(town.World, Ours, middle), Sights.Of(town.World, city, middle)));
        }
    }

    // The large forest is better, but nobody of the city ever saw it.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void The_mayor_chooses_a_forest_that_the_own_city_knows(bool hasFog)
    {
        var (town, city, _, _) = Neighbors.Two([], [(Good.Wood, 60), (Good.Tool, 9), (Good.Bread, 60)]);
        town.Tree(88, 84);
        for (var i = 0; i < 56; i++)
        {
            town.Tree(43 + (i % 8), 101 + (i / 8));
        }
        town.World.Set(new Entity(city), Busy);
        Sights.Begin(town.World, hasFog ? Explore : Vision.Absolute);
        town.Until(() => Find(town, city, BuildingType.WoodCamp) != null, 1_000);
        Assert.Equal(hasFog, town.World.Get<Building>(Find(town, city, BuildingType.WoodCamp)!.Value).Column > 70);
    }

    // The only stone lies where our people live, or near the neighbor and unknown to us.
    [Theory]
    [InlineData(false, 16, true)]
    [InlineData(true, 16, false)]
    [InlineData(true, 62, true)]
    public void The_mayor_opens_a_quarry_only_on_stone_that_the_own_city_knows(bool hasFog, int stone, bool hasQuarry)
    {
        var town = new SmallTown(110, (c, _) => c >= stone && c < stone + 12 ? Ground.Stone : Ground.Grass);
        var city = town.City(90, 55);
        town.Building(BuildingType.Store, 88, 50, 0, (Good.Wood, 140), (Good.Stone, 40), (Good.Bread, 60), (Good.Tool, 9)).For(town, city);
        town.Building(BuildingType.Well, 94, 50).For(town, city);
        town.Farm(80, 60, 60).For(town, city);
        town.Building(BuildingType.WoodCamp, 98, 66).For(town, city);
        town.Tree(100, 74);
        for (var i = 0; i < 3; i++)
        {
            town.Settler(88 + i, 58).For(town, city);
        }
        town.Puppet(20, 55);
        town.World.Set(new Entity(city), Busy);
        Sights.Begin(town.World, hasFog ? Explore : Vision.Absolute);
        town.Run(9_000);
        Assert.Equal(hasQuarry, Find(town, city, BuildingType.Quarry) != null);
    }

    [Fact]
    public void An_order_asks_the_view_of_the_city_that_gives_it()
    {
        var (town, city, _, _) = Neighbors.Two([], []);
        town.World.Set(new Entity(city), Busy);
        Sights.Begin(town.World, Explore);
        var field = Farming.Farms.Suggest(town.World, new(BuildingType.Farm, 88, 64, 0), 40, city: city);
        Assert.Equal(40, field.Count);
        Assert.Empty(Farming.Farms.Suggest(town.World, new(BuildingType.Farm, 88, 64, 0), 40));
        Order[] orders = [new PlaceFarm(88, 64, 0, field), new PlaceRoad(new([new Cell(84, 56)])), new PlaceBuilding(BuildingType.Hut, 80, 50, 0)];
        foreach (var order in orders)
        {
            town.Order(order);
        }
        town.Run(1);
        Assert.Equal([Refusal.NotSeen, Refusal.NotSeen, Refusal.NotSeen], town.World.All<RefusedOrder>().Select(item => item.Component.Reason));
        foreach (var order in orders)
        {
            OrderSystem.Give(town.World, order, city: city);
        }
        town.Run(1);
        Assert.All([BuildingType.Farm, BuildingType.Road, BuildingType.Hut], type => Assert.NotNull(Find(town, city, type)));
    }
}
