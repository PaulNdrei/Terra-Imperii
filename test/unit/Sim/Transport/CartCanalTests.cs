using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Terrain;
using Xunit;

namespace Terra.Sim.Tests.Transport;

// Wheels and water: what a canal does to a cart.
public sealed partial class CartTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Wheels_cross_a_canal_only_on_a_bridge_and_without_one_the_hands_do_the_work(bool hasBridge)
    {
        var (town, store, cart, _) = Yard();
        Dig(town, 30);
        if (hasBridge)
        {
            town.Building(BuildingType.Road, 30, 44);
        }
        town.Person(12, 36);
        HashSet<int> crossed = [];
        town.Until(() =>
        {
            var wheels = Cell.Of(town.World.Get<Position>(cart));
            if (wheels.C == 30)
            {
                crossed.Add(wheels.R);
            }
            return town.Stored(store, Good.Stone) == 8;
        }, 6_000);
        Assert.Equal(hasBridge ? [44] : [], crossed);
    }

    [Fact]
    public void A_cart_comes_out_of_a_new_canal_and_stays_there()
    {
        var (town, _, cart, _) = Yard();
        var column = Cell.Of(town.World.Get<Position>(cart)).C;
        Dig(town, column);
        town.Run(200);
        var (wheels, poles) = (town.World.Get<Position>(cart), State(town, cart).Poles);
        Assert.NotEqual(column, Cell.Of(wheels).C);
        Assert.NotEqual(column, Cell.Of(poles).C);
        town.Run(50);
        Assert.Equal((wheels, poles), (town.World.Get<Position>(cart), State(town, cart).Poles));
    }

    private static void Dig(SmallTown town, int column)
    {
        for (var r = 0; r < 64; r++)
        {
            if (town.World.All<Building>().All(item => !item.Component.Covers(new(column, r))))
            {
                town.Building(BuildingType.Canal, column, r);
            }
        }
    }
}
