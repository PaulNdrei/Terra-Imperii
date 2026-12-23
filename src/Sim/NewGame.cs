using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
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
    public static World Create(ulong seed, IReadOnlyList<ISystem> systems, bool hasNeighbor = false, Civilization civilization = Civilization.Rome, Civilization neighbor = Civilization.Rome)
    {
        var world = new World(seed, systems);
        LandGenerator.Fill(world, seed);
        Culture.Settle(world, civilization);
        Village.Settle(world, seed);
        return hasNeighbor ? WithNeighbor(world, seed, neighbor) : world;
    }

    /// <summary>The names of the maps of real places, for <see cref="Create(string, IReadOnlyList{ISystem}, bool, Civilization, Civilization)"/>.</summary>
    public static IReadOnlyList<string> Maps => RealMap.Names;

    /// <summary>
    /// The name of the real place of a land, or null for a new land. A save does not keep the name, so the shape tells it.
    /// </summary>
    public static string? MapOf(Land land) => RealMap.Names.FirstOrDefault(name => RealMap.Load(name).Fits(land));

    /// <summary>A world on a real part of the Earth, such as "latium". It is the same one each time.</summary>
    public static World Create(string map, IReadOnlyList<ISystem> systems, bool hasNeighbor = false, Civilization civilization = Civilization.Rome, Civilization neighbor = Civilization.Rome)
    {
        var place = RealMap.Load(map);
        return Create(place, place.Seed, systems, hasNeighbor, civilization, neighbor);
    }

    /// <summary>The same place with other people, another neighbor and other luck. Tests play one map in several ways.</summary>
    internal static World Create(RealMap place, ulong seed, IReadOnlyList<ISystem> systems, bool hasNeighbor, Civilization civilization = Civilization.Rome, Civilization neighbor = Civilization.Rome)
    {
        var world = new World(seed, systems);
        LandGenerator.Fill(world, place);
        Culture.Settle(world, civilization);
        Village.Settle(world, seed);
        return hasNeighbor ? WithNeighbor(world, seed, neighbor) : world;
    }

    private static World WithNeighbor(World world, ulong seed, Civilization neighbor)
    {
        if (NeighborSite.Find(world) is { } place)
        {
            var city = world.Create();
            world.Set(city, new City(NeighborSite.Name(seed), place));
            world.Set(city, Character.Create(seed));
            Culture.Settle(world, neighbor, city.Id);
            Village.Settle(world, seed, city.Id);
        }
        return world;
    }
}
