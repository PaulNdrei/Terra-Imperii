using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Living;
using Terra.Sim.Terrain;
using Terra.Sim.Work;
using Xunit;
using static Terra.Sim.Tests.Living.Settlers;

namespace Terra.Sim.Tests.Living;

// Who goes to work far away serves the body first. Else the hunger calls the person back at the door.
public sealed class FarWorkTests
{
    private const int Near = 40;
    private const int Far = 170;

    private static readonly Needs Morning = Needs.Fresh with { Food = 580, Water = 1000 };

    [Fact]
    public void A_digger_of_a_far_quarry_works_a_third_of_the_daylight()
    {
        var (town, digger) = Digger(Far, Morning, 60);
        var work = 0;
        for (var i = 0; i < Clock.NightStart; i++)
        {
            town.World.Tick();
            work += IsDoing(town, digger, Deed.Dig) ? 1 : 0;
        }
        Assert.InRange(work, Clock.NightStart / 3, Clock.NightStart);
    }

    [Theory]
    [InlineData(Far, 580, 1000, 60, ErrandKind.Eat)]
    [InlineData(Near, 580, 1000, 60, ErrandKind.Craft)]
    [InlineData(Far, 1000, 600, 60, ErrandKind.Drink)]
    [InlineData(Near, 1000, 600, 60, ErrandKind.Craft)]
    [InlineData(Far, 1000, 1000, 60, ErrandKind.Craft)]
    // The last bread of a hungry city stays until somebody is really hungry.
    [InlineData(Far, 580, 1000, 2, ErrandKind.Craft)]
    public void The_way_to_the_work_decides_what_comes_first(int quarry, int food, int water, int loaves, ErrandKind first)
    {
        var (town, digger) = Digger(quarry, Needs.Fresh with { Food = food, Water = water }, loaves);
        town.Until(() => town.World.Has<Errand>(digger), 10);
        Assert.Equal(first, town.World.Get<Errand>(digger).Kind);
    }

    // The food is farther than the work here, but the walk to the work would be for nothing.
    [Fact]
    public void Who_would_arrive_hungry_turns_to_the_food_at_once()
    {
        var (town, digger) = Digger(Far, Needs.Fresh with { Food = 450, Water = 1000 }, 60, 100);
        town.Until(() => town.World.Has<Errand>(digger), 10);
        Assert.Equal(ErrandKind.Eat, town.World.Get<Errand>(digger).Kind);
    }

    [Fact]
    public void Nobody_eats_for_ever_before_a_walk_that_is_longer_than_a_full_stomach()
    {
        var (town, digger) = Digger(380, Needs.Fresh with { Food = 300, Water = 1000 }, 60, size: 400);
        town.Building(BuildingType.Well, 374, 10);
        town.Until(() => IsDoing(town, digger, Deed.Dig), Day);
    }

    private static bool IsDoing(SmallTown town, Entity person, Deed deed) =>
        town.World.TryGet<Doing>(person, out var doing) && doing.Act.Deed == deed;

    private static (SmallTown Town, Entity Digger) Digger(int quarry, Needs needs, int loaves, int at = 14, int size = 200)
    {
        var town = new SmallTown(size, (c, _) => c >= quarry ? Ground.Stone : Ground.Grass);
        town.Building(BuildingType.Store, 10, 10, 0, (Good.Bread, loaves));
        town.Building(BuildingType.Well, 18, 10);
        var place = town.Building(BuildingType.Quarry, quarry, 10);
        var digger = town.Settler(at, 18, needs: needs);
        town.World.Set(digger, new Job(place.Id, true));
        return (town, digger);
    }
}
