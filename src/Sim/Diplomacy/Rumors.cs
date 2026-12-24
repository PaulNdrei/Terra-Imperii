using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Sight;
using Terra.Sim.Terrain;

namespace Terra.Sim.Diplomacy;

/// <summary>How a neighbor heard of our buildings. The page of the relation says it beside the reasons.</summary>
public static class Rumors
{
    /// <summary>The neighbor knows this building only from somebody who told it, or null.</summary>
    public static KnownBuilding? Of(World world, int city, int building) => Vision.Of(world).IsAbsolute
        ? null
        : Sights.Buildings(world, city).FirstOrDefault(item => item.Id == building && item.Told != Teller.Eyes);

    /// <summary>The newest building so near that it makes the neighbor afraid, when somebody told the neighbor about it.</summary>
    public static KnownBuilding? LastClose(World world, int city, int other)
    {
        var middle = Cell.Of(Ownership.Middle(world, city));
        return Outlook.Buildings(world, city, other).LastOrDefault(item => DiplomacySystem.IsClose(item, middle)) is { } last ? Of(world, city, last.Id) : null;
    }
}
