using Terra.Sim.Borders;
using Terra.Sim.Core;
using Terra.Sim.Paths;
using Terra.Sim.Work;

namespace Terra.Sim.Cities.Planning;

/// <summary>Chooses the next order of a city: it gives points to each wish and follows the one on top.</summary>
internal sealed class CityPlanner(World world, int city, Mayor mayor, Plans plans, Ways ways, Woods woods, Territory territory)
{
    public void Decide() =>
        throw new NotImplementedException($"{world.Now} {city} {mayor.Name} {plans.Sites} {ways} {woods} {territory}");
}
