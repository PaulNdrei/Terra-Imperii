using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Terrain.Generation;

namespace Terra.Sim.Terrain;

public static class NewGame
{
    /// <summary>
    /// A world with its land and its first village, and with a neighbor if the caller asks for one. The seed decides all
    /// of it. A land with no good second place has no neighbor.
    /// </summary>
    public static World Create(ulong seed, IReadOnlyList<ISystem> systems, bool hasNeighbor = false)
    {
        var world = new World(seed, systems);
        LandGenerator.Fill(world, seed);
        Village.Settle(world, seed);
        if (hasNeighbor && NeighborSite.Find(world) is { } place)
        {
            var city = world.Create();
            world.Set(city, new City(NeighborSite.Name(seed), place));
            world.Set(city, Character.Create(seed));
            Village.Settle(world, seed, city.Id);
        }
        return world;
    }
}
