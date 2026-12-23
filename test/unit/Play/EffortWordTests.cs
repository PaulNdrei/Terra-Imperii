using Terra.Play.History;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Goods;
using Terra.Sim.Notices;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using Terra.Sim.Tests;
using Terra.Sim.Work;
using Xunit;
using RuleNotice = Terra.Sim.Notices.Notice;

namespace Terra.Play.Tests;

// The advice looks at the stock first, and the player has one choice for each kind of work.
public sealed class EffortWordTests
{
    private static readonly Texts English = Texts.Load("en");
    private readonly SmallTown _town = new();

    private string[] Lines() => [.. CityWords.AllNotices(_town.World, English).Select(notice => notice.Text)];

    private void EmptyCamp(Severity severity) =>
        _town.World.Set(_town.World.Create(), new RuleNotice(NoticeKind.NoTrees, severity, SmallTown.At(9, 9), 0, 1, 0, 0));

    [Theory]
    // With 40 logs to spare nobody needs a camp. The last camp is worth a word early, and another one only when wood is low.
    [InlineData(45, Severity.Warning, false)]
    [InlineData(20, Severity.Warning, true)]
    [InlineData(20, Severity.Info, false)]
    [InlineData(5, Severity.Info, true)]
    public void A_camp_without_trees_asks_for_another_one_only_when_the_city_needs_wood(int logs, Severity severity, bool isSaid)
    {
        _town.Building(BuildingType.Store, 20, 20, 0, (Good.Wood, logs));
        EmptyCamp(severity);
        Assert.Equal(isSaid ? ["The wood camp has no trees near it. Build another one beside a forest"] : [], Lines());
    }

    [Fact]
    public void A_camp_that_nobody_needs_says_so_and_is_no_problem()
    {
        var store = _town.Building(BuildingType.Store, 20, 20, 0, (Good.Wood, 45));
        var camp = _town.Building(BuildingType.WoodCamp, 40, 40);
        Assert.Equal("The city has enough wood. The people help to carry", BuildingWords.State(_town.World, English, camp.Id));
        Assert.Empty(Lines());
        Assert.Equal(Level.Good, LifeWords.Of(_town.World, English, LifePage.Work, LifeTime.Day).Rows.Single().Level);

        Assert.Equal(0, EffortWords.OpenJobs(_town.World, camp));

        _town.World.Set(store, new Stock(Amounts.Empty));
        Assert.Equal(3, EffortWords.OpenJobs(_town.World, camp));
        Assert.Equal("Nobody works here yet", BuildingWords.State(_town.World, English, camp.Id));
        Assert.Equal(["Wood camp: nobody works here"], Lines());
        var row = LifeWords.Of(_town.World, English, LifePage.Work, LifeTime.Day).Rows.Single();
        Assert.Equal((Level.Bad, BuildingType.WoodCamp), (row.Level, row.Work));
    }

    [Fact]
    public void A_full_shelf_is_only_worth_a_word_when_no_store_has_room_for_a_good_that_the_city_needs()
    {
        _town.Building(BuildingType.Store, 20, 20, 0, (Good.Wood, 80), (Good.Bread, 80));
        Assert.Equal(["The store has no more room for bread"], Lines());
        _town.Building(BuildingType.Store, 40, 20);
        Assert.Empty(Lines());
    }

    [Fact]
    public void A_choice_shows_at_once_also_while_its_order_waits()
    {
        Assert.Equal(Effort.Normal, EffortWords.Of(_town.World, [], BuildingType.Quarry));
        ChooseEffort[] waiting = [new(BuildingType.Quarry, Effort.Less), new(BuildingType.Quarry, Effort.More), new(BuildingType.Farm, Effort.Less)];
        Assert.Equal(Effort.More, EffortWords.Of(_town.World, waiting, BuildingType.Quarry));
        _town.Order(waiting[0]);
        _town.Run(1);
        Assert.Equal(Effort.Less, EffortWords.Of(_town.World, [], BuildingType.Quarry));
        Assert.Equal(1, EffortWords.OpenJobs(_town.World, _town.Building(BuildingType.Quarry, 40, 40)));

        // The key goes through all of them.
        var (all, now) = (new HashSet<Effort>(), Effort.Normal);
        while (all.Add(now))
        {
            now = EffortWords.After(now);
        }
        Assert.Equal(EffortWords.All.Count, all.Count);
    }

    [Fact]
    public void The_help_names_the_stock_only_where_the_choice_changes_one()
    {
        Assert.EndsWith("The city keeps twice as much stone.", EffortWords.Help(English, BuildingType.Quarry, Effort.More));
        Assert.EndsWith("The city keeps half as much wood.", EffortWords.Help(English, BuildingType.WoodCamp, Effort.Less));
        Assert.Equal(English["effort.More.help"], EffortWords.Help(English, BuildingType.Farm, Effort.More));
        Assert.Equal(English["effort.Normal.help"], EffortWords.Help(English, BuildingType.WoodCamp, Effort.Normal));
    }
}
