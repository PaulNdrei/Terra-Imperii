using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Costs;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;
using Xunit;

namespace Terra.Sim.Tests.Costs;

public sealed class CostTests
{
    private readonly SmallTown _town = new();
    private readonly Ways _ways = new();

    private World World => _town.World;

    private CostEstimate Of(BuildingType type, int c, int r) => CostEstimates.Of(World, _ways, new(type, c, r, 0));

    [Fact]
    public void A_far_place_costs_more_work_and_a_store_near_it_makes_it_cheap()
    {
        _town.Building(BuildingType.Store, 4, 4, 0, (Good.Wood, 40), (Good.Stone, 40));
        var (near, far) = (Of(BuildingType.Hut, 12, 6), Of(BuildingType.Hut, 55, 55));
        Assert.True(far.Total > near.Total * 2, $"{near.Total} and {far.Total}");
        Assert.True(far.Carry[Good.Wood] > near.Carry[Good.Wood]);
        Assert.Equal(0, near.Carry[Good.Stone]);
        _town.Building(BuildingType.Store, 50, 46, 0, (Good.Wood, 40));
        Assert.True(Of(BuildingType.Hut, 55, 55).Total < far.Total / 2);
    }

    [Fact]
    public void A_good_that_nobody_has_comes_from_its_maker()
    {
        var unknown = Of(BuildingType.Well, 30, 30).Total;
        _town.Building(BuildingType.Quarry, 30, 20);
        var made = Of(BuildingType.Well, 30, 30).Total;
        Assert.True(made < unknown);
        _town.Building(BuildingType.Store, 34, 34, 0, (Good.Stone, 40));
        Assert.True(Of(BuildingType.Well, 30, 30).Total < made);
    }

    // A village begins like this: older sites wait for all the wood, and no camp stands yet.
    [Fact]
    public void A_far_place_costs_more_also_when_nobody_has_the_good()
    {
        World.Set(_town.Building(BuildingType.Hut, 8, 8), new Household(4, true, 0, false, false));
        Assert.True(Of(BuildingType.Hut, 55, 55).Carry[Good.Wood] * 2 > Of(BuildingType.Hut, 12, 6).Carry[Good.Wood] * 3);
    }

    [Fact]
    public void Goods_that_an_older_site_waits_for_do_not_count_for_a_new_one()
    {
        _town.Building(BuildingType.Store, 4, 4, 0, (Good.Wood, 8));
        var alone = Of(BuildingType.Hut, 12, 6).Total;
        var older = _town.Site(BuildingType.Hut, 20, 6);
        Assert.True(Of(BuildingType.Hut, 12, 6).Total > alone);
        Assert.Equal(CostEstimates.Of(World, _ways, World.Get<Building>(older)).Clear, CostEstimates.Left(World, _ways, older).Clear);
        Assert.True(CostEstimates.Left(World, _ways, older).Total < Of(BuildingType.Hut, 12, 6).Total);
    }

    [Fact]
    public void A_tree_on_the_place_is_work_too()
    {
        _town.Building(BuildingType.Store, 4, 4, 0, (Good.Wood, 40));
        var open = Of(BuildingType.Hut, 40, 40);
        _town.Tree(41, 41);
        var wood = Of(BuildingType.Hut, 40, 40);
        Assert.Equal(0, open.Clear);
        Assert.True(wood.Clear > 0);
    }

    [Fact]
    public void The_menu_names_the_least_work_and_a_road_costs_for_each_cell()
    {
        _town.Building(BuildingType.Store, 4, 4, 0, (Good.Wood, 40), (Good.Stone, 40));
        var hut = Of(BuildingType.Hut, 12, 6);
        Assert.InRange(CostEstimates.Least(BuildingKinds.Of(BuildingType.Hut, default)).Total, 1, hut.Total);
        var (one, ten) = (Of(BuildingType.Road, 20, 20), CostEstimates.Of(World, _ways, new(BuildingType.Road, 20, 20, 0), copies: 10));

        // The people go from cell to cell, so ten of them cost less than ten roads.
        Assert.InRange(ten.Total, one.Total * 4, one.Total * 9);
        Assert.InRange(CostEstimates.Down(World, _ways, new(BuildingType.Hut, 12, 6, 0), 0).Total, 1, hut.Build);
    }

    [Fact]
    public void A_question_changes_nothing()
    {
        _town.Building(BuildingType.Store, 4, 4, 0, (Good.Wood, 40));
        _town.Building(BuildingType.Quarry, 30, 20);
        var site = _town.Site(BuildingType.Store, 40, 40);
        _town.Person(10, 10);
        _town.Run(50);
        var before = World.StateHash();
        foreach (var type in Enum.GetValues<BuildingType>())
        {
            Of(type, 20, 40);
        }
        CostEstimates.Left(World, _ways, site);
        Assert.Equal(before, World.StateHash());
    }

    [Fact]
    public void A_site_counts_the_work_of_its_people_and_keeps_it_when_it_is_ready()
    {
        _town.Building(BuildingType.Store, 10, 10, 0, (Good.Wood, 40));
        var site = _town.Site(BuildingType.Hut, 30, 20);
        _town.Tree(31, 21);
        Construction.MarkTrees(World, site, World.Get<Building>(site).Covers);
        _town.Person(12, 18);
        _town.Run(1);
        var planned = World.Get<SiteWork>(site).Planned;
        Assert.True(planned is { Total: > 0, Clear: > 0 });

        // Halfway, some work is done and some is to go.
        _town.Until(() => World.Get<SiteWork>(site).Done.Build > 0, 20_000);
        Assert.InRange(CostEstimates.Left(World, _ways, site).Total, 1, planned.Total);
        var ticks = _town.Until(() => !World.Has<Site>(site), 20_000);
        var (done, still) = World.Get<SiteWork>(site);
        Assert.Equal(planned, still);
        Assert.True(done.Carry[Good.Wood] > 0 && done.Clear > 0 && done.Build > 0);

        // One person did all of it, so it is no more than the time that went by.
        Assert.InRange(done.Total, ticks / 2, World.Now + 20);
    }

    [Fact]
    public void A_ready_road_forgets_its_work()
    {
        _town.Building(BuildingType.Store, 10, 10, 0, (Good.Stone, 10));
        var road = _town.Site(BuildingType.Road, 20, 20);
        _town.Person(12, 18);
        _town.Until(() => World.Has<SiteWork>(road), 5);
        _town.Until(() => !World.Has<Site>(road), 5_000);
        Assert.False(World.Has<SiteWork>(road));
    }
}
