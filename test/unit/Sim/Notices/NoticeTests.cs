using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Goods;
using Terra.Sim.Living;
using Terra.Sim.Moods;
using Terra.Sim.Notices;
using Terra.Sim.Tests.Living;
using Xunit;
using static Terra.Sim.Tests.Living.Settlers;

namespace Terra.Sim.Tests.Notices;

public sealed class NoticeTests
{
    private static Notice? Find(SmallTown town, NoticeKind kind) =>
        town.World.All<Notice>().Select(item => item.Component).SingleOrDefault(notice => notice.Kind == kind);

    [Fact]
    public void A_city_with_no_food_warns_first_and_much_later_loses_people()
    {
        var (town, _) = Hamlet(2, 4, (Good.Bread, 50), (Good.Wood, 40));
        var warned = town.Until(() => Find(town, NoticeKind.LittleFood) is { Severity: Severity.Warning }, Day);
        var danger = town.Until(() => Find(town, NoticeKind.LittleFood) is { Severity: Severity.Danger }, 2 * Day);
        var died = town.Until(() => CityLog.Of(town.World).DiedOfHunger > 0, 5 * Day);
        // Ten real minutes are one day.
        Assert.True(danger > Day / 4 && died > Day, $"{warned}, {danger}, {died}");
        Assert.Contains(town.World.All<Notice>(), item => item.Component is { Kind: NoticeKind.DiedOfHunger, Severity: Severity.Danger });
        Assert.All(town.World.All<Notice>().GroupBy(item => item.Component.Kind), group => Assert.Single(group));
    }

    [Fact]
    public void The_food_notice_goes_away_with_the_problem_and_keeps_its_start_while_it_lasts()
    {
        var (town, store) = Hamlet(1, 2, (Good.Bread, 12));
        town.Run(60);
        var first = Find(town, NoticeKind.LittleFood)!;
        Assert.Equal(store.Id, first.Place);
        town.Run(200);
        Assert.Equal(first.Since, Find(town, NoticeKind.LittleFood)!.Since);
        town.World.Set(store, new Stock(Amounts.Of((Good.Bread, 80))));
        town.Run(100);
        Assert.Null(Find(town, NoticeKind.LittleFood));
    }

    [Theory]
    [InlineData(1, Severity.Info)]
    [InlineData(2, Severity.Warning)]
    [InlineData(3, Severity.Danger)]
    public void The_warning_about_wood_comes_long_before_the_winter(int day, Severity severity)
    {
        var (town, store) = Hamlet(2, 2);
        for (var i = 0; i <= day; i++)
        {
            town.World.Set(store, new Stock(Amounts.Of((Good.Bread, 80))));
            town.Run(i == day ? 100 : Day);
        }
        Assert.Equal(severity, Find(town, NoticeKind.LittleFuel)?.Severity);
        town.World.Set(store, new Stock(Amounts.Of((Good.Bread, 80), (Good.Wood, 60))));
        town.Run(100);
        Assert.Null(Find(town, NoticeKind.LittleFuel));
    }

    [Fact]
    public void Homes_far_from_water_and_people_without_a_home_give_one_notice_each()
    {
        var town = new SmallTown(200);
        town.Building(BuildingType.Well, 10, 10);
        town.Building(BuildingType.Hut, 150, 150);
        for (var i = 0; i < 8; i++)
        {
            town.Settler(150 + i, 156);
        }
        town.Run(60);
        Assert.Equal((Severity.Warning, 1), (Find(town, NoticeKind.WaterFar)!.Severity, Find(town, NoticeKind.WaterFar)!.Count));
        Assert.Equal(3, Find(town, NoticeKind.NoHome)!.Count);
        town.Building(BuildingType.Well, 158, 150);
        town.Building(BuildingType.Hut, 160, 160);
        town.Run(700);
        Assert.Null(Find(town, NoticeKind.WaterFar));
        Assert.Null(Find(town, NoticeKind.NoHome));
    }

    [Fact]
    public void News_counts_the_people_and_ends_after_a_day()
    {
        var town = new SmallTown();
        for (var i = 0; i < 3; i++)
        {
            Deaths.Die(town.World, town.Settler(20 + i, 20), DeathCause.Cold);
        }
        Assert.Equal(3, Find(town, NoticeKind.DiedOfCold)!.Count);
        town.Run(Day + 100);
        Assert.Null(Find(town, NoticeKind.DiedOfCold));
    }

    // 22 loaves for four people last a little longer than the time that starts a notice.
    [Theory]
    [InlineData(12, true)]
    [InlineData(22, false)]
    public void The_food_notice_ends_a_little_later_than_it_starts_so_it_does_not_blink(int before, bool stays)
    {
        var (town, store) = Hamlet(1, 2, (Good.Bread, before));
        town.Run(51);
        Assert.Equal(before == 12, Find(town, NoticeKind.LittleFood) != null);
        town.World.Set(store, new Stock(Amounts.Of((Good.Bread, 22))));
        town.Run(100);
        Assert.Equal(stays, Find(town, NoticeKind.LittleFood) != null);
    }

    [Fact]
    public void Unhappy_people_give_a_notice_after_half_a_bad_day_and_it_becomes_urgent_before_they_leave()
    {
        var town = new SmallTown();
        town.WaitUntil(2 * Day);
        var person = town.Settler(20, 20);
        void Sad(int since) => town.World.Set(person, new Mood(-50, MoodReasons.None, town.World.Now - since));
        Sad(0);
        town.Run(51);
        Assert.Null(Find(town, NoticeKind.Unhappy));
        Sad(Day / 2);
        town.Run(100);
        Assert.Equal(Severity.Warning, Find(town, NoticeKind.Unhappy)!.Severity);
        Sad(MigrationSystem.Patience - (Day / 4));
        town.Run(100);
        Assert.Equal(Severity.Danger, Find(town, NoticeKind.Unhappy)!.Severity);
    }
}
