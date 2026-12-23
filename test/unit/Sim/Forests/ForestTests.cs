using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Forests;
using Terra.Sim.Goods;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests.Forests;

public sealed class ForestTests
{
    private const int Year = Calendar.TicksPerYear;

    // The tree stands south of the person, so it falls to the south.
    private static Entity Cut(SmallTown town, int c, int r)
    {
        var tree = town.Tree(c, r);
        Fells.Start(town.World, tree, SmallTown.At(c, r - 1), 0);
        return tree;
    }

    [Fact]
    public void A_tree_falls_away_from_the_person_and_then_its_logs_lie_beside_the_stump()
    {
        var town = new SmallTown();
        var tree = town.Tree(20, 20);
        var me = town.Puppet(20, 19);
        town.Do(me, Act.WalkTo(tree));
        town.Do(me, Act.Work(Deed.Chop, tree));
        Assert.False(town.World.Has<Tree>(tree));
        Assert.True(town.World.Get<Falling>(tree).AlongZ > 900);
        Assert.Empty(town.World.All<Pile>());
        town.Run(Falling.Ticks);
        Assert.False(town.World.Has<Falling>(tree));
        var (pile, logs) = Assert.Single(town.World.All<Pile>());
        Assert.Equal((Good.Wood, 4), (logs.Good, logs.Amount));
        Assert.False(Reach.Near(town.World.Get<Position>(pile), town.World.Get<Position>(tree), 1_500));
        Assert.True(Reach.Near(town.World.Get<Position>(pile), town.World.Get<Position>(tree), 2_000));
    }

    [Fact]
    public void A_worker_waits_until_the_tree_lies_and_then_carries_the_first_log()
    {
        var town = new SmallTown();
        town.Building(BuildingType.Store, 30, 30);
        var tree = town.Tree(20, 20);
        var person = town.Person(20, 18);

        // Other work, which must wait too.
        Piles.Drop(town.World, SmallTown.At(40, 20), Good.Stone, 4);
        town.Order(new Send(person.Id, new(ErrandKind.Chop, tree.Id)));
        town.Until(() => town.World.Has<Falling>(tree), 3_000);
        town.Run(2);
        var here = town.World.Get<Position>(person);
        town.Run(Falling.Ticks - 10);
        Assert.Equal(here, town.World.Get<Position>(person));
        town.Until(() => town.World.Get<Hands>(person).Load == Good.Wood, 100);
    }

    [Fact]
    public void A_tree_does_not_fall_on_a_house_or_on_another_tree()
    {
        var town = new SmallTown();
        town.Building(BuildingType.Store, 18, 22);
        var tree = Cut(town, 20, 20);
        Assert.True(town.World.Get<Falling>(tree).AlongZ < 900);
        town.Tree(40, 42);
        var other = Cut(town, 40, 40);
        Assert.True(town.World.Get<Falling>(other).AlongZ < 900);
    }

    [Fact]
    public void A_new_tree_grows_where_the_old_one_stood()
    {
        var town = new SmallTown();
        town.Tree(26, 20);
        var tree = Cut(town, 20, 20);
        town.Run(Year - 100);
        Assert.True(town.World.Get<Stump>(tree).Stands(town.World.Now));
        town.Run(200);
        Assert.False(town.World.Has<Stump>(tree));
        Assert.True(town.World.Get<Sapling>(tree).Grown(town.World.Now) < 100);
        town.Run(3 * Year / 2);
        Assert.InRange(town.World.Get<Sapling>(tree).Grown(town.World.Now), 400, 600);
        town.Run((3 * Year / 2) + 100);
        Assert.False(town.World.Has<Sapling>(tree));
        Assert.InRange(town.World.Get<Tree>(tree).SizePermille, 750, 1250);
    }

    [Fact]
    public void A_cut_wood_grows_again_from_its_edge_and_two_computers_agree()
    {
        SmallTown Play()
        {
            var town = new SmallTown();
            town.Tree(2, 32);
            for (var i = 0; i < 24; i++)
            {
                // More than 60 m wide, so the last trees need a seed of the first ones.
                Cut(town, 8 + (i / 3 * 4), 28 + (i % 3 * 4));
            }
            return town;
        }
        var (one, other) = (Play(), Play());
        one.Run((4 * Year) + 2_000);
        other.Run((4 * Year) + 2_000);
        var part = one.World.All<Tree>().Count;
        Assert.InRange(part, 5, 24);
        Assert.Equal(one.World.StateHash(), other.World.StateHash());
        one.Run(5 * Year);
        Assert.Equal(25, one.World.All<Tree>().Count);
    }

    [Fact]
    public void No_tree_grows_in_a_yard_or_far_from_all_trees()
    {
        var town = new SmallTown();
        town.Tree(10, 10);
        var alone = Cut(town, 50, 50);
        var beside = Cut(town, 18, 10);
        town.Building(BuildingType.Well, 20, 10);
        town.Run(2 * Year);
        Assert.True(town.World.Has<Stump>(alone));
        Assert.True(town.World.Has<Stump>(beside));
        Assert.Empty(town.World.All<Sapling>());
    }

    [Fact]
    public void A_road_a_site_and_a_field_take_the_place_of_stumps_and_young_trees()
    {
        var town = new SmallTown();
        var stump = Cut(town, 20, 20);
        town.Run(Falling.Ticks + 1);
        var young = town.World.Create();
        town.World.Set(young, SmallTown.At(30, 30));
        town.World.Set(young, new Sapling(TreeKind.Pine, 1000, 0, 0));
        town.Building(BuildingType.Road, 20, 20);
        town.Site(BuildingType.WoodCamp, 30, 30);
        Assert.Empty(town.World.All<Stump>());
        Assert.Empty(town.World.All<Sapling>());
        Assert.False(town.World.Has<Position>(stump));
    }

    [Fact]
    public void The_logs_of_a_tree_that_falls_on_a_new_site_are_not_lost()
    {
        var town = new SmallTown();
        var tree = Cut(town, 30, 30);
        town.Site(BuildingType.WoodCamp, 30, 30);
        town.Run(Falling.Ticks + 1);
        Assert.Equal(4, town.Total(Good.Wood));
        Assert.False(town.World.Has<Position>(tree));
    }
}
