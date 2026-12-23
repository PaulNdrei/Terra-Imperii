using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Moods;
using Terra.Sim.Notices;
using Terra.Sim.Terrain;
using Terra.Sim.Tests.Living;
using Terra.Sim.Work;
using Xunit;
using static Terra.Sim.Tests.Living.Settlers;

namespace Terra.Sim.Tests.Families;

public sealed class FamilyTests
{
    [Fact]
    public void Two_single_adults_marry_and_live_together_but_brother_and_sister_do_not()
    {
        var town = new SmallTown();
        town.Building(BuildingType.Hut, 20, 20);
        var parents = town.Couple(20, 28, age: 44);
        var sister = town.Child(22, 28, 18, parents);
        var brother = town.Child(24, 28, 20, parents);
        town.World.Set(brother, town.World.Get<Citizen>(brother) with { Sex = Sex.Male });
        town.Run(1_100);
        Assert.Equal(0, Family.Of(town.World, sister).Partner);
        var groom = town.Settler(26, 28, 22, sex: Sex.Male);
        town.Run(700);
        Assert.Equal(groom.Id, Family.Of(town.World, sister).Partner);
        Assert.Equal(sister.Id, Family.Of(town.World, groom).Partner);
    }

    [Theory]
    [InlineData(2, 80, 1)]
    [InlineData(3, 80, 0)] // The home is full
    [InlineData(2, 12, 0)] // There is little food
    public void A_couple_has_a_child_when_the_home_has_a_bed_and_the_city_has_food(int children, int bread, int births)
    {
        var (town, store) = Hamlet(1, 1);
        var (mother, father) = (town.World.All<Needs>()[0].Entity, town.World.All<Needs>()[1].Entity);
        for (var i = 0; i < children; i++)
        {
            town.Child(20 + i, 35, 5 + i, (mother, father));
        }
        for (var day = 0; day < 20; day++)
        {
            town.World.Set(store, new Stock(Amounts.Of((Good.Bread, bread), (Good.Wood, 40))));
            town.Run(Day);
        }
        Assert.Equal(births, CityLog.Of(town.World).Born);
        Assert.Equal(2 + children + births, town.People());
        if (births > 0)
        {
            var child = town.World.All<Needs>()[^1].Entity;
            Assert.Equal((mother.Id, father.Id), (Family.Of(town.World, child).Mother, Family.Of(town.World, child).Father));
            Assert.Equal(town.HomeOf(mother), town.HomeOf(child));
            Assert.InRange(Body.Age(town.World.Get<Citizen>(child), town.World.Now), 0, 5);
        }
    }

    [Fact]
    public void Old_people_die_and_young_ones_do_not()
    {
        var town = new SmallTown();
        for (var i = 0; i < 12; i++)
        {
            town.Settler(10 + i, 20, age: i < 6 ? 90 : 40);
        }
        for (var i = 0; i < 8 * Day && town.People() > 6; i++)
        {
            foreach (var (person, _) in i % 500 == 0 ? town.World.All<Needs>() : [])
            {
                town.World.Set(person, Needs.Fresh);
            }
            town.World.Tick();
        }
        Assert.Equal(6, CityLog.Of(town.World).DiedOfAge);
        Assert.All(town.World.All<Citizen>(), item => Assert.True(Body.Age(item.Component, town.World.Now) < 50));
    }

    [Fact]
    public void The_goods_of_a_dead_person_lie_outside_the_building_where_a_carrier_can_take_them()
    {
        var town = new SmallTown();
        var hut = town.Building(BuildingType.Hut, 20, 20);
        var person = town.Settler(21, 21);
        town.World.Set(person, new Hands(Good.Bread, 4, Good.Tool));
        Deaths.Die(town.World, person, DeathCause.OldAge);
        Assert.False(town.World.Has<Citizen>(person));
        Assert.Equal((4, 1), (town.Total(Good.Bread), town.Total(Good.Tool)));
        var door = town.World.Get<Building>(hut).Entrance;
        Assert.All(town.World.All<Pile>(), pile => Assert.Equal(door, Cell.Of(town.World.Get<Position>(pile.Entity))));
    }

    [Theory]
    [InlineData(80, true, true)]
    [InlineData(10, true, false)] // Too little food
    [InlineData(80, false, false)] // No free home
    public void A_new_family_comes_only_to_a_city_with_food_and_a_free_home(int bread, bool hasRoom, bool comes)
    {
        var (town, store) = Hamlet(hasRoom ? 2 : 1, 2, (Good.Bread, bread));
        if (!hasRoom)
        {
            town.Settler(20, 35, 30);
        }
        for (var i = 0; i < 12 && CityLog.Of(town.World).Arrived == 0; i++)
        {
            town.Run(600);
            town.World.Set(store, new Stock(Amounts.Of((Good.Bread, bread))));
        }
        Assert.Equal(comes, CityLog.Of(town.World).Arrived >= 2);
        if (comes)
        {
            var guest = town.World.All<Needs>()[^1].Entity;
            Assert.NotEqual(0, town.HomeOf(guest));
            Assert.Contains(town.World.All<Notice>(), item => item.Component.Kind == NoticeKind.FamilyCame);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void New_people_do_not_come_to_a_sad_city(bool isSad)
    {
        var (town, store) = Hamlet(2, 2, (Good.Bread, 80));
        for (var i = 0; i < 120 && CityLog.Of(town.World).Arrived == 0; i++)
        {
            foreach (var (person, _) in town.World.All<Mood>())
            {
                town.World.Set(person, new Mood(isSad ? -3 : 3, MoodReasons.None));
            }
            town.World.Set(store, new Stock(Amounts.Of((Good.Bread, 80))));
            // The arrivals look at the mood before it changes again.
            town.Run(town.World.Now == 0 ? 599 : i % 2 == 0 ? 1 : 599);
        }
        Assert.Equal(isSad, CityLog.Of(town.World).Arrived == 0);
    }

    [Fact]
    public void Nobody_leaves_with_a_body_that_the_player_controls()
    {
        var town = new SmallTown();
        town.WaitUntil(MigrationSystem.Patience);
        var (woman, man) = town.Couple(30, 36);
        town.World.Set(woman, new Controlled());
        town.World.Set(woman, new Mood(-50, MoodReasons.None, 0));
        town.World.Set(woman, new Grief(town.World.Now + Day));
        for (var i = 0; i < 20; i++)
        {
            town.Run(300);
            town.World.Set(woman, Needs.Fresh);
        }
        Assert.False(town.World.Has<Leaving>(man));
    }

    [Fact]
    public void Very_unhappy_people_leave_on_foot_after_a_long_time_and_take_nothing_away()
    {
        var town = new SmallTown();
        var store = town.Building(BuildingType.Store, 30, 30, 0, (Good.Tool, 3), (Good.Bread, 80));
        town.Building(BuildingType.Well, 38, 30);
        var (woman, man) = town.Couple(30, 36);
        foreach (var person in new[] { woman, man })
        {
            town.World.Set(person, new Mood(-50, MoodReasons.None, 0));
        }
        // Without a home, with porridge and after a death, nobody feels fine.
        for (var i = 0; !town.World.Has<Leaving>(woman); i++)
        {
            Assert.True(i < 3 * Day);
            foreach (var person in i % 100 == 0 ? new[] { woman, man } : [])
            {
                town.World.Set(person, new Grief(town.World.Now));
                town.World.Set(person, town.NeedsOf(person) with { LastMeal = Good.Grain, Food = 900 });
            }
            town.World.Tick();
        }
        Assert.InRange(town.World.Now, MigrationSystem.Patience, 3 * Day);
        Assert.True(town.World.Has<Leaving>(man));
        town.Run(20);
        Assert.Empty(town.World.All<Job>());
        town.Until(() => town.People() == 0, Day - 100);
        Assert.Equal(2, CityLog.Of(town.World).Left);
        Assert.Equal(3, town.Total(Good.Tool));
        Assert.Equal(80, town.Total(Good.Bread));
        Assert.Equal(80, town.Stored(store, Good.Bread));
    }
}
