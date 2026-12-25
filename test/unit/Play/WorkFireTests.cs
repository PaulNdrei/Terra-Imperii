using Terra.Play.Time;
using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Tests;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Play.Tests;

public sealed class WorkFireTests
{
    [Fact]
    public void The_fire_of_a_farm_burns_only_while_a_worker_is_there_and_awake()
    {
        var town = new SmallTown();
        var farm = town.Building(BuildingType.Farm, 10, 20);
        var worker = town.Person(60, 60);
        town.World.Set(worker, new Job(farm.Id, false));
        Assert.Empty(WorkFires.Lit(town.World));

        town.World.Set(worker, town.World.Get<Position>(farm));
        Assert.Equal([farm.Id], WorkFires.Lit(town.World));

        town.World.Set(worker, new Doing(new(Deed.Sleep, farm.Id), 0, long.MaxValue));
        Assert.Empty(WorkFires.Lit(town.World));
    }

    [Fact]
    public void The_fire_and_the_lamps_of_a_temple_never_go_out()
    {
        var town = new SmallTown();
        var temple = town.Building(BuildingType.Temple, 10, 20);
        Assert.Equal([temple.Id], WorkFires.Lit(town.World));
        Assert.Equal([temple.Id], HouseLights.Lit(town.World));
    }
}
