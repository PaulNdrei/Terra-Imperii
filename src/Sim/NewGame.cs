using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Terrain.Generation;
using Terra.Sim.Terrain.Maps;

namespace Terra.Sim.Terrain;

public static class NewGame
{
    /// <summary>A world with its land and its first village. The seed decides all of it.</summary>
    public static World Create(ulong seed, IReadOnlyList<ISystem> systems, Civilization civilization = Civilization.Rome)
    {
        var world = new World(seed, systems);
        LandGenerator.Fill(world, seed);
        Culture.Settle(world, civilization);
        Village.Settle(world, seed);
        return world;
    }

    /// <summary>The names of the maps of real places, for <see cref="Create(string, IReadOnlyList{ISystem}, Civilization)"/>.</summary>
    public static IReadOnlyList<string> Maps => RealMap.Names;

    /// <summary>A world on a real part of the Earth, such as "latium". It is the same one each time.</summary>
    public static World Create(string map, IReadOnlyList<ISystem> systems, Civilization civilization = Civilization.Rome)
    {
        var place = RealMap.Load(map);
        var world = new World(place.Seed, systems);
        LandGenerator.Fill(world, place);
        Culture.Settle(world, civilization);
        Village.Settle(world, place.Seed);
        return world;
    }
}
