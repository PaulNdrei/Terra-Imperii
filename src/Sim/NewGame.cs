using Terra.Sim.Core;
using Terra.Sim.Terrain.Generation;

namespace Terra.Sim.Terrain;

public static class NewGame
{
    /// <summary>A world with its land, its trees and its stone. The seed decides all of it.</summary>
    public static World Create(ulong seed, IReadOnlyList<ISystem> systems)
    {
        var world = new World(seed, systems);
        LandGenerator.Fill(world, seed);
        return world;
    }
}
