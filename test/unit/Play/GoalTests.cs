using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Sight;
using Terra.Sim.Tests;
using Xunit;

namespace Terra.Play.Tests;

// A new city has little stone, and the rock can be far away. The goals must always name something that the player can do.
public sealed class GoalTests
{
    private readonly SmallTown _town = new();
    private readonly GoalList _goals = new();

    private World World => _town.World;

    [Fact]
    public void While_people_walk_to_a_far_quarry_the_goals_go_on_with_the_food()
    {
        _town.Building(BuildingType.Well, 4, 4);
        Assert.Equal(("Quarry", null), Next());
        var quarry = _town.Site(BuildingType.Quarry, 40, 40);
        Assert.Equal(("Mill", null), Next());
        World.Remove<Site>(quarry);
        Assert.Equal(("Mill", "Quarry"), Next());
        Assert.Equal(("Mill", null), Next());
    }

    // More homes would take the logs and the hands of the quarry, and nothing goes on without its stone.
    [Fact]
    public void After_the_food_the_goals_wait_for_the_quarry()
    {
        _town.Building(BuildingType.Well, 4, 4);
        var quarry = _town.Site(BuildingType.Quarry, 40, 40);
        Assert.Equal(("Mill", null), Next());
        _town.Building(BuildingType.Mill, 4, 12);
        _town.Building(BuildingType.Bakery, 4, 20);
        Assert.Equal(("Quarry", "Mill"), Next());

        // The good news comes once, also for a goal that waited before.
        World.Remove<Site>(quarry);
        Assert.Equal(("Homes", "Quarry"), Next());
        Assert.Equal(("Homes", null), Next());
    }

    [Fact]
    public void A_goal_that_waits_for_stone_lets_the_next_one_come()
    {
        AddFood();
        var quarry = _town.Building(BuildingType.Quarry, 40, 50);
        for (var i = 0; i < 5; i++)
        {
            _town.Building(BuildingType.Hut, 40, 4 + (i * 6));
        }
        var store = _town.Building(BuildingType.Store, 20, 4, 0, (Good.Wood, 60));
        Assert.Equal(("Store", null), Next());
        var site = _town.Site(BuildingType.Store, 20, 20);
        Assert.Equal(("GoodLife", null), Next());

        // With the stone in the city, the site only needs some time, and the plate says so.
        World.Set(store, new Stock(Amounts.Of((Good.Wood, 60), (Good.Stone, 4))));
        Assert.Equal(("Store", null), Next());

        // When all others are done or wait too, the plate says what the first one waits for, and what helps.
        World.Set(store, new Stock(Amounts.Of((Good.Wood, 60))));
        _town.Site(BuildingType.Temple, 30, 40);
        Assert.Equal(("Store", null), Next());
        Assert.Equal("Store: the site waits for 4 stones. Your quarry gives too little. Choose more work there.", Goals.Words(World, Texts.Load("en"), _goals.Current));
        World.Destroy(quarry);
        Assert.Equal("Store: it needs 4 stones. Build a quarry", Goals.Words(World, Texts.Load("en"), _goals.Current));
        _town.Site(BuildingType.Quarry, 40, 50);
        Assert.Equal("Store: the site waits for 4 stones. The stone comes when the quarry is ready.", Goals.Words(World, Texts.Load("en"), _goals.Current));
        World.Remove<Site>(site);
        Assert.Equal(("GoodLife", "Store"), Next());
    }

    // More wood is work for the player, so the plate stays there.
    [Fact]
    public void A_site_that_also_lacks_logs_does_not_only_wait()
    {
        _town.Building(BuildingType.Well, 4, 4);
        _town.Building(BuildingType.Quarry, 40, 50);
        _town.Site(BuildingType.Mill, 4, 12);
        Assert.Equal(("Mill", null), Next());
        Assert.Equal("Mill: the site waits for 8 logs and 8 stones", Goals.Words(World, Texts.Load("en"), _goals.Current));
    }

    [Fact]
    public void A_goal_with_a_missing_building_does_not_wait()
    {
        AddFood();
        _town.Building(BuildingType.Quarry, 40, 50);
        _town.Building(BuildingType.Store, 20, 4, 0, (Good.Wood, 60));
        for (var i = 0; i < 3; i++)
        {
            _town.Building(BuildingType.Hut, 40, 4 + (i * 6));
        }
        _town.Site(BuildingType.BrickHouse, 20, 20);
        Assert.Equal(("Homes", null), Next());
        _town.Site(BuildingType.BrickHouse, 20, 30);
        Assert.Equal(("Store", null), Next());
    }

    // The player gave the stone of the start to a road. Now only the quarry helps.
    [Fact]
    public void Food_that_waits_for_stone_does_not_send_the_player_past_the_quarry()
    {
        _town.Building(BuildingType.Well, 4, 4);
        _town.Building(BuildingType.Store, 20, 4, 0, (Good.Wood, 60));
        _town.Site(BuildingType.Mill, 4, 12);
        _town.Site(BuildingType.Bakery, 4, 20);
        Assert.Equal(("Quarry", null), Next());
        _town.Site(BuildingType.Quarry, 40, 40);
        Assert.Equal(("Quarry", null), Next());
    }

    // Nobody can show the way to a rock that nobody saw. The stone of the start brings the bread first.
    [Fact]
    public void On_a_land_to_explore_the_quarry_comes_after_the_food()
    {
        Sights.Begin(World, new Vision(false, true));
        Assert.Equal(["Well", "Mill", "Bakery", "Quarry", "Homes"], Goals.Steps(World).Take(5).Select(goal => goal.Name));
    }

    private void AddFood()
    {
        _town.Building(BuildingType.Well, 4, 4);
        _town.Building(BuildingType.Mill, 4, 12);
        _town.Building(BuildingType.Bakery, 4, 20);
    }

    private (string? Next, string? Reached) Next()
    {
        var reached = _goals.Update(World);
        var steps = Goals.Steps(World);
        return (_goals.Current < 0 ? null : steps[_goals.Current].Name, reached < 0 ? null : steps[reached].Name);
    }
}
