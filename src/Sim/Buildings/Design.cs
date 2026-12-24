using Terra.Sim.Civilizations;

namespace Terra.Sim.Buildings;

/// <summary>A building that a city can choose: its type, and whose way to build it.</summary>
/// <param name="Type">The type.</param>
/// <param name="People">The people who invented it, or null for the own way of the city.</param>
public readonly record struct Design(BuildingType Type, Civilization? People = null)
{
    public static implicit operator Design(BuildingType type) => new(type);

    /// <summary>A building of the world is of this design. One with no people fits each way to build it.</summary>
    public bool Fits(BuildingType type, Civilization builders) => Type == type && (People is null || People == builders);
}
