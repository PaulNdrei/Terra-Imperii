using Terra.Measure;
using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Homes;
using Terra.Sim.Orders;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests;

// The city that measures the speed of the rules. An idle one would measure nothing.
public sealed class GrownCityTests
{
    [Fact]
    public void A_grown_city_has_its_people_at_home_and_they_work_on_new_sites()
    {
        var world = GrownCity.Create(100);
        var people = Ownership.All<Citizen>(world, Ownership.FirstCity);
        Assert.Equal(100, people.Count);
        Assert.Single(world.All<City>());
        GrownCity.Extend(world);
        for (var i = 0; i < 100; i++)
        {
            world.Tick();
        }
        Assert.All(people, person => Assert.True(world.Has<Resident>(person.Entity)));
        Assert.Empty(world.All<RefusedOrder>());
        Assert.NotEmpty(world.All<Site>());
        var busy = world.All<Errand>().Count(item => world.Has<Doing>(item.Entity));
        Assert.True(busy > 30, $"{busy} people work.");
    }
}
