using Terra.Play.Goods;
using Terra.Play.History;
using Terra.Play.Selections;
using Terra.Play.Words;
using Terra.Sim;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Goods;
using Terra.Sim.History;
using Terra.Sim.Living;
using Terra.Sim.Moods;
using Terra.Sim.Terrain;
using Terra.Sim.Tests;
using Terra.Sim.Tests.Living;
using Terra.Sim.Work;
using Xunit;
using static Terra.Sim.Tests.Living.Settlers;

namespace Terra.Play.Tests;

public sealed class GrowthWordTests
{
    private static readonly Texts English = Texts.Load("en");

    private static string[] Missing(IReadOnlyList<GrowthLine> lines) => [.. lines.Where(line => !line.IsMet).Select(line => line.Text)];

    [Fact]
    public void Each_missing_condition_says_its_numbers_and_the_repair()
    {
        var (town, store) = Hamlet(1, 2, (Good.Bread, 6), (Good.Wood, 3));
        town.Run(1);
        foreach (var (person, _) in town.World.All<Needs>())
        {
            town.World.Set(person, new Mood(-8, new([new(MoodCause.NoWork, -8)])));
        }
        var lines = GrowthWords.Families(town.World, English);
        Assert.Equal(
            ["No home has two free beds. Build a hut", $"Little food: for {CityWords.Days(English, Pantry())} days with the new family, and 3.5 are needed. Build a farm", "Little wood: 3 of 4 logs. Build a wood camp", "People are unhappy. What hurts most: Has nothing to do"],
            Missing(lines));
        Assert.Equal([BuildingType.Hut, BuildingType.Farm, BuildingType.WoodCamp, null], lines.Select(line => line.Help!.Build));
        Assert.Equal(4, lines[^1].People.Count);

        // The repair follows what the city has already.
        var farm = town.Farm(12, 20, 20);
        var camp = town.Site(BuildingType.WoodCamp, 44, 20);
        lines = GrowthWords.Families(town.World, English);
        Assert.EndsWith("Give people work in the farm", lines[1].Text);
        Assert.EndsWith("Finish the wood camp", lines[2].Text);
        Assert.Equal((farm.Id, camp.Id), (lines[1].Help!.Target, lines[2].Help!.Target));
        town.World.Set(store, new Stock(Amounts.Of((Good.Bread, 80), (Good.Wood, 20))));
        lines = GrowthWords.Families(town.World, English);
        Assert.Equal([false, true, true, false], lines.Select(line => line.IsMet));
        Assert.Equal("Enough wood: 20 logs", lines[2].Text);

        int Pantry() => Growth.Families(town.World)[1].Now;
    }

    // The way from the field to the bread has three workplaces, and the first weak one is the reason for the hunger.
    [Fact]
    public void The_repair_for_food_names_the_workplace_that_is_missing_and_not_always_the_farm()
    {
        var (town, _) = Hamlet(1, 3, (Good.Bread, 1), (Good.Wood, 40));
        Hire(town.Farm(12, 20, 20), 0);
        Says("Build a mill", BuildingType.Mill);
        Hire(town.Building(BuildingType.Mill, 44, 20), 1);
        Says("Build a bakery", BuildingType.Bakery);
        var site = town.Site(BuildingType.Bakery, 44, 30);
        Assert.Equal(site.Id, Says("Finish the bakery", null));
        town.World.Destroy(site);
        var bakery = town.Building(BuildingType.Bakery, 44, 40);
        Assert.Equal(bakery.Id, Says("Give people work in the bakery", null));
        Hire(bakery, 2);

        // Everybody works, and the first harvest is not in yet. So one more farm would help nobody.
        Says("The first harvest is still in the field", null);
        town.World.Set(town.World.All<Land>()[0].Entity, GoodsLog.Empty with { Made = Amounts.Of((Good.Grain, 20)) });
        Says("Build another farm", BuildingType.Farm);

        // Flour for everybody waits for an oven.
        town.World.Set(bakery, new Stock(Amounts.Of((Good.Flour, 8))));
        Says("Build another bakery", BuildingType.Bakery);

        void Hire(Entity place, int person) => town.World.Set(town.World.All<Needs>()[person].Entity, new Job(place.Id, false));

        int Says(string repair, BuildingType? build)
        {
            var line = GrowthWords.Families(town.World, English)[1];
            Assert.EndsWith($". {repair}", line.Text);
            Assert.Equal(build, line.Help!.Build);
            return line.Help.Target;
        }
    }

    [Fact]
    public void Each_workplace_of_the_food_of_each_people_has_a_repair() =>
        Assert.All(
            from people in Enum.GetValues<Civilization>() from type in PeopleKinds.Of(people).FoodChain from state in "none site empty more".Split(' ') select $"growth.advice.{type}.{state}",
            key => Assert.True(English.Has(key), key));

    // A family of five fills a hut alone. One more hut would not help it.
    [Theory]
    [InlineData(3, "No young couple has a free bed at home. A brick house has one more bed", BuildingType.BrickHouse)]
    [InlineData(1, "No young couple has a free bed at home. Build a hut", BuildingType.Hut)]
    public void A_full_family_needs_a_larger_home_and_a_shared_home_needs_a_second_one(int children, string text, BuildingType build)
    {
        var (town, _) = Hamlet(1, 0, (Good.Bread, 80), (Good.Wood, 20));
        var couple = town.Couple(24, 35);
        for (var i = 0; i < children; i++)
        {
            town.Child(26 + i, 36, 5 + i, couple);
        }
        for (var i = children; i < 3; i++)
        {
            town.Settler(30 + i, 36, 60);
        }
        town.Run(1);
        var line = Assert.Single(GrowthWords.Births(town.World, English), line => !line.IsMet && line.Part == GrowthPart.Beds);
        Assert.Equal((text, build, couple.Woman.Id), (line.Text, line.Help!.Build, line.Help.Target));
    }

    [Fact]
    public void No_page_says_that_all_is_well_while_nobody_can_come()
    {
        var (town, store) = Hamlet(3, 2, (Good.Bread, 40), (Good.Grain, 20), (Good.Wood, 40));
        town.Run(1);
        BeHappy();
        // The people have nothing to do, so the page of the work has its own line.
        Assert.Equal([true, true, false, true], Enum.GetValues<LifePage>().Select(page => Look(page).IsWell));
        Assert.Equal("All is ready: a new family comes soon", Look(LifePage.People).Growth!.Outlook);
        town.World.Set(store, new Stock(Amounts.Of((Good.Bread, 14), (Good.Wood, 40))));
        Assert.All(Enum.GetValues<LifePage>(), page => Assert.False(Look(page).IsWell));
        Assert.StartsWith("No new family comes now. Little food", Assert.Single(Look(LifePage.Mood).Problems).Text);
        Assert.Equal([true, false, true, true], Look(LifePage.People).Growth!.Families.Select(row => row.IsDone));
        Assert.Null(Look(LifePage.Mood).Growth);

        // In winter nobody travels. The player can repair nothing, but the city does not grow.
        FillStore();
        town.WaitUntil(3 * Calendar.TicksPerDay);
        town.Building(BuildingType.Hut, 14, 44);
        FillStore();
        BeHappy();
        Assert.False(GrowthWords.StandsStill(town.World));
        Assert.Equal("Nobody travels in winter. New families come again in spring", Look(LifePage.People).Growth!.Outlook);
        Assert.Empty(Look(LifePage.Mood).Problems);
        Assert.False(Look(LifePage.Mood).IsWell);

        LifeSheet Look(LifePage page) => LifeWords.Of(town.World, English, page, LifeTime.Day);

        void FillStore() => town.World.Set(store, new Stock(Amounts.Of((Good.Bread, 900), (Good.Wood, 900))));

        void BeHappy()
        {
            foreach (var (person, _) in town.World.All<Needs>())
            {
                town.World.Set(person, new Mood(5, MoodReasons.None));
            }
        }
    }

    [Fact]
    public void A_traveller_speaks_in_the_notices_and_is_nobody_of_a_city()
    {
        var town = new SmallTown();
        town.Building(BuildingType.Store, 30, 30);
        var person = town.Person(34, 34);
        town.World.Set(person, new Sim.Cities.Owner(person.Id));
        town.World.Set(person, new Traveller(GrowthPart.Food, SmallTown.At(0, 0), 0));
        Assert.Empty(CityWords.AllNotices(town.World, English));
        Assert.Equal(("Walks to the store", ""), GrowthWords.Passer(town.World, English, person.Id));
        Assert.Equal(("Looks for a home", "Walks to the store"), (PersonWords.Job(town.World, English, person.Id), PersonWords.Doing(town.World, English, person.Id)));
        town.World.Set(person, new Traveller(GrowthPart.Food, SmallTown.At(0, 0), 0, 0));
        var notice = Assert.Single(CityWords.AllNotices(town.World, English));
        Assert.Equal(("A traveller at the store: “Good land, but little bread.”", person.Id), (notice.Text, notice.Target));
        Assert.True(Kind.Of(town.World, person.Id).IsForeign);
        var (words, help) = GrowthWords.Passer(town.World, English, person.Id);
        Assert.Equal("“Good land, but little bread.”", words);
        Assert.StartsWith("Little food", help);
        Assert.Equal(0, CityState.Of(town.World).People);
        town.WaitUntil(Traveller.Stands);
        Assert.Equal(("Goes on to another place", ""), GrowthWords.Passer(town.World, English, person.Id));
        Assert.Equal("Goes on to another place", PersonWords.Doing(town.World, English, person.Id));
        Assert.DoesNotContain(CityWords.AllNotices(town.World, English), item => item.Key == "notice.traveller");
    }

    // The code makes these keys from parts, so nothing else finds a missing one.
    [Theory]
    [InlineData("traveller.Food traveller.Wood traveller.Mood growth.advice.Farm.none growth.advice.Farm.site growth.advice.Farm.empty")]
    [InlineData("growth.advice.Farm.more growth.advice.WoodCamp.none growth.advice.WoodCamp.site growth.advice.WoodCamp.empty growth.advice.WoodCamp.more growth.family.Beds")]
    [InlineData("growth.family.Food growth.family.Wood growth.family.Mood growth.birth.Couple growth.birth.Beds growth.birth.Food")]
    [InlineData("growth.birth.Mood growth.doors growth.winter growth.soon growth.stands")]
    public void Each_reason_and_each_repair_has_words(string keys) =>
        Assert.All(keys.Split(' '), key => Assert.True(English.Has(key), key));

    // The bread went 60, 24, 48, 60 in the first minute, because a load in the hands did not count.
    [Fact]
    public void In_the_first_minutes_a_number_of_the_bar_changes_only_when_something_happened()
    {
        var world = NewGame.Create(7, GameRules.Systems());
        var (before, was) = (CityGoods.Count(world)[(int)Good.Bread].Total, GoodsLog.Of(world));
        Assert.Equal(60, before);
        var mostInHands = 0;
        for (var i = 0; i < 1_200; i++)
        {
            world.Tick();
            var (count, log) = (CityGoods.Count(world)[(int)Good.Bread], GoodsLog.Of(world));
            Assert.Equal(before + log.Made[Good.Bread] - was.Made[Good.Bread] - (log.Used[Good.Bread] - was.Used[Good.Bread]), count.Total);
            mostInHands = Math.Max(mostInHands, count.InHands);
            (before, was) = (count.Total, log);
        }
        Assert.True(mostInHands > 5);
    }

    [Fact]
    public void A_site_says_whether_the_goods_are_missing_or_only_not_there_yet()
    {
        var town = new SmallTown();
        var store = town.Building(BuildingType.Store, 28, 28, 0, (Good.Stone, 60));
        var site = town.Site(BuildingType.Well, 40, 28);
        var need = BuildingKinds.Of(BuildingType.Well, Civilization.Rome).Cost[Good.Stone];
        Assert.Equal($"The city has all of it: {need} stones. Somebody brings it soon", BuildingWords.State(town.World, English, site.Id));
        Assert.Equal($"Well: the city has the {need} stones. Somebody brings them soon", Goals.Words(town.World, English, 0));
        var carrier = town.Person(30, 34);
        town.World.Set(carrier, new Errand(ErrandKind.Haul, site.Id, store.Id, Good.Stone, 2));
        Assert.Equal("On the way: 2 stones. The city has the rest too", BuildingWords.State(town.World, English, site.Id));
        Assert.Equal("Well: 2 stones on the way, and the city has the rest too", Goals.Words(town.World, English, 0));
        town.World.Set(town.Person(31, 34), new Errand(ErrandKind.Haul, site.Id, store.Id, Good.Stone, need));
        Assert.Equal($"On the way: {need} stones", BuildingWords.State(town.World, English, site.Id));
        Assert.Equal($"Well: {need} stones on the way", Goals.Words(town.World, English, 0));

        // The last two stones are in the hands of the carrier, and two sites cannot have the same ones.
        town.World.Set(store, new Stock(Amounts.Of((Good.Stone, need - 2))));
        town.World.Set(carrier, new Hands(Good.Stone, 2, Good.None));
        Assert.StartsWith("On the way", BuildingWords.State(town.World, English, site.Id));
        var second = town.Site(BuildingType.Well, 48, 28);
        Assert.Equal($"The site waits for {need} stones", BuildingWords.State(town.World, English, second.Id));
        town.World.Set(store, new Stock(Amounts.Of((Good.Stone, 1))));
        Assert.Equal($"The site waits for {need - 3} stones", BuildingWords.State(town.World, English, site.Id));
    }
}
