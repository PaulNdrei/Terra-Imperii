using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Terrain.Generation;
using Terra.Sim.Terrain.Maps;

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
        return hasNeighbor ? WithNeighbor(world, seed) : world;
    }

    /// <summary>The names of the maps of real places, for <see cref="Create(string, IReadOnlyList{ISystem}, bool)"/>.</summary>
    public static IReadOnlyList<string> Maps => RealMap.Names;

    /// <summary>A world on a real part of the Earth, such as "latium". It is the same one each time.</summary>
    public static World Create(string map, IReadOnlyList<ISystem> systems, bool hasNeighbor = false)
    {
        var place = RealMap.Load(map);
        var world = new World(place.Seed, systems);
        LandGenerator.Fill(world, place);
        Village.Settle(world, place.Seed);
        return hasNeighbor ? WithNeighbor(world, place.Seed) : world;
    }

    private static World WithNeighbor(World world, ulong seed)
    {
        if (NeighborSite.Find(world) is { } place)
        {
            var city = world.Create();
            world.Set(city, new City(NeighborSite.Name(seed), place));
            world.Set(city, Character.Create(seed));
            Village.Settle(world, seed, city.Id);
        }
        return world;
    }
}
