using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Tests.Living;
using Terra.Sim.Work;
using Xunit;
using static Terra.Sim.Tests.Living.Settlers;

namespace Terra.Sim.Tests.Homes;

public sealed class HomeTests
{
    [Fact]
    public void A_family_lives_together_and_a_home_never_has_more_people_than_beds()
    {
        var town = new SmallTown();
        for (var i = 0; i < 3; i++)
        {
            town.Building(BuildingType.Hut, 20 + (i * 6), 20);
        }
        List<Entity[]> families = [];
        for (var i = 0; i < 3; i++)
        {
            var parents = town.Couple(20 + (i * 4), 30);
            families.Add([parents.Woman, parents.Man, town.Child(20 + (i * 4), 31, 4, parents), town.Child(21 + (i * 4), 31, 6, parents)]);
        }
        for (var i = 0; i < 4; i++)
        {
            town.Settler(20 + i, 34);
        }
        town.Run(1);
        Assert.All(families, family => Assert.Single(family.Select(person => town.HomeOf(person)).Distinct()));
        Assert.Equal([5, 5, 5], town.World.All<Household>().Select(item => item.Component.People));
        // 16 people and 15 beds.
        Assert.Single(town.World.All<Needs>(), item => town.HomeOf(item.Entity) == 0);
    }

    [Fact]
    public void A_family_moves_to_a_better_home_when_it_is_ready()
    {
        var town = new SmallTown();
        town.Building(BuildingType.Hut, 20, 20);
        var (woman, man) = town.Couple(20, 30);
        town.Run(1);
        var house = town.Building(BuildingType.BrickHouse, 30, 20);
        town.Run(Day / 50);
        Assert.Equal([house.Id, house.Id], [town.HomeOf(woman), town.HomeOf(man)]);
    }

    [Fact]
    public void A_worker_with_a_long_walk_moves_to_a_home_near_the_work()
    {
        var town = new SmallTown(120);
        town.Building(BuildingType.Hut, 10, 10);
        var person = town.Settler(10, 15);
        town.Run(1);
        var near = town.Building(BuildingType.Hut, 100, 90);
        town.Run(200);
        Assert.NotEqual(near.Id, town.HomeOf(person));
        town.World.Set(person, new Job(town.Building(BuildingType.WoodCamp, 104, 100).Id, true));
        town.Run(200);
        Assert.Equal(near.Id, town.HomeOf(person));
    }

    [Fact]
    public void Carriers_fill_the_pantry_so_the_family_eats_at_home()
    {
        var (town, _) = Hamlet(1, 2, (Good.Bread, 60));
        var home = town.World.All<Building>().Single(item => item.Component.Type == BuildingType.Hut).Entity;
        town.Until(() => town.Stored(home, Good.Bread) >= 12, 1_500);
        Assert.Equal(0, town.Stored(home, Good.Grain));
        Assert.Equal(0, town.Stored(home, Good.Wood));
        var person = town.World.All<Needs>()[0].Entity;
        town.World.Set(person, town.NeedsOf(person) with { Food = 200 });
        town.Until(() => town.NeedsOf(person).Food > 600, 1_200);
        Assert.True(town.IsIn(person, home.Id));
    }
}
