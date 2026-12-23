using Terra.Game.Buildings;
using Terra.Sim.Buildings;
using Terra.Sim.Work;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Lamps;

/// <summary>
/// Gives the lamps of the real city to the light: each ready building where people live or work has its windows and the
/// lamp at its door. A building site, a store and a workshop with no worker stay dark.
/// </summary>
internal sealed class CityLamps(SimWorld world, CityView city, LampLight light)
{
    private (long, long, long, long) _seen = (-1, -1, -1, -1);
    private HashSet<int> _lit = [];

    /// <summary>Reads the world again after a tick. The lamps change only when another building has light.</summary>
    public void Follow()
    {
        var now = (world.Revision<Building>(), world.Revision<Site>(), world.Revision<Demolition>(), world.Revision<Job>());
        if (now == _seen)
        {
            return;
        }
        _seen = now;
        var workplaces = world.All<Job>().Select(job => job.Component.Workplace).ToHashSet();
        var lit = world.All<Building>()
            .Where(item => !world.Has<Site>(item.Entity) && !world.Has<Demolition>(item.Entity))
            .Where(item => item.Component.Type == BuildingType.Hut || workplaces.Contains(item.Entity.Id))
            .Select(item => item.Entity.Id)
            .Where(city.Views.ContainsKey)
            .ToHashSet();
        if (lit.SetEquals(_lit))
        {
            return;
        }
        _lit = lit;
        light.Show(lit.Order().Select(id => city.Views[id]).SelectMany(view => Lamp.OfBuilding(view.Model.Markers, view.Transform)));
    }
}
