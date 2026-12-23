using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Terrain;

namespace Terra.Sim.Civilizations;

/// <summary>Says to which civilization a city belongs.</summary>
/// <remarks>
/// The city of the player has it on the entity of the land. An entity of its own would give each person another number,
/// and then the names and the choices of all people would change.
/// </remarks>
public sealed record Culture(Civilization Civilization)
{
    /// <summary>The civilization of the city of the player. An old city has no culture, and it is Roman.</summary>
    public static Civilization Of(World world) =>
        world.All<Culture>() is [var (_, culture), ..] ? culture.Civilization : Civilization.Rome;

    /// <summary>A building as the people of the city make it. A building keeps this look also when the city changes.</summary>
    public static Building Plan(World world, BuildingType type, int column, int row, int turn) =>
        new(type, column, row, turn) { Builders = Of(world) };

    internal static void Settle(World world, Civilization civilization) =>
        world.Set(world.All<Land>()[0].Entity, new Culture(civilization));
}
