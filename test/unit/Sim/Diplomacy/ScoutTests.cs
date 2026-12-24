using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.Sight;
using Terra.Sim.Terrain;
using Terra.Sim.Tests.Cities;
using Terra.Sim.Tests.Living;
using Xunit;

namespace Terra.Sim.Tests.Diplomacy;

// People of a computer city walk by what they know, and never by what the fog hides.
public sealed class ScoutTests
{
    private const int Ours = Ownership.FirstCity;
    private const int Day = Calendar.TicksPerDay;

    // The west is stone in one of the two games. Nobody of the city ever saw it.
    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public void On_a_map_to_explore_the_searchers_choose_no_place_by_hidden_land(bool isMapKnown, bool isSame)
    {
        Position[] Places(Ground west)
        {
            var town = new SmallTown(200, (c, _) => c < 110 ? west : Ground.Grass);
            var city = town.City(170, 100);
            town.Building(BuildingType.Store, 168, 98, 0, (Good.Bread, 60)).For(town, city);
            for (var i = 0; i < 6; i++)
            {
                town.Settler(168 + i, 104).For(town, city);
            }
            Sights.Begin(town.World, new(isMapKnown, true));
            Scouts.Send(town.World, new(), city, Ours);
            Scouts.Send(town.World, new(), city, Ours);
            return [.. town.World.All<Lookout>().Select(item => item.Component.Place)];
        }
        Assert.Equal(2, Places(Ground.Grass).Length);
        Assert.Equal(isSame, Places(Ground.Grass).SequenceEqual(Places(Ground.Stone)));
    }

    // Our first store is gone, and the new one stands where nobody of them ever was.
    [Fact]
    public void A_messenger_goes_to_the_place_that_the_own_city_knows_and_finds_the_new_store_from_there()
    {
        var (town, city, store, _) = Neighbors.Two([(Good.Bread, 60)], [(Good.Bread, 60)]);
        Sights.Begin(town.World, new(IsMapKnown: true, HasFog: true));
        town.World.Set(new Entity(city), new SightSystem().Story(town.World, Ours, city));
        town.World.Destroy(store);
        town.Building(BuildingType.Store, 14, 98, 0, (Good.Bread, 60));
        var old = SmallTown.At(16, 50);
        var nearest = int.MaxValue;
        town.Until(() =>
        {
            foreach (var (person, journey) in town.World.All<Journey>().Where(item => item.Component.Purpose == Purpose.Greet))
            {
                var at = town.World.Get<Position>(person);
                nearest = Math.Min(nearest, Math.Max(Math.Abs(at.X - old.X), Math.Abs(at.Z - old.Z)));
            }
            return town.Messenger(Purpose.Greet) != 0;
        }, Day);
        Assert.InRange(nearest, 0, 30_000);
        Assert.InRange(town.World.Get<Position>(new(town.Messenger(Purpose.Greet))).Z, 180_000, 220_000);
    }
}
