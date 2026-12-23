using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Terrain;
using Terra.Sim.Tests.Terrain;
using Xunit;

namespace Terra.Sim.Tests;

public sealed class VillageTests
{
    [Fact]
    public void The_first_people_stand_outside_and_their_buildings_do_not_touch()
    {
        for (ulong seed = 1; seed <= 20; seed++)
        {
            var world = Lands.World(seed);
            var buildings = world.All<Building>().Select(item => item.Component).ToArray();
            Assert.Equal(5, buildings.Length);
            Assert.Equal(buildings.Sum(building => building.Cells().Count()), buildings.SelectMany(building => building.Cells()).Distinct().Count());
            foreach (var (person, _) in world.All<Citizen>())
            {
                var cell = Cell.Of(world.Get<Position>(person));
                Assert.DoesNotContain(buildings, building => building.Covers(cell));
            }
        }
    }
}
