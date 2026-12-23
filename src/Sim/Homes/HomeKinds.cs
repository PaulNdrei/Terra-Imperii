using Terra.Sim.Buildings;

namespace Terra.Sim.Homes;

/// <summary>What a home gives.</summary>
/// <param name="Beds">The most people who live here.</param>
/// <param name="Comfort">What it adds to the mood. A family moves to a better home when it is free.</param>
public sealed record HomeKind(int Beds, int Comfort);

public static class HomeKinds
{
    private static readonly HomeKind Hut = new(5, 0);
    private static readonly HomeKind BrickHouse = new(6, 20);

    /// <summary>The home, or null for a building where nobody sleeps.</summary>
    public static HomeKind? Of(BuildingType type) => type switch
    {
        BuildingType.Hut => Hut,
        BuildingType.BrickHouse => BrickHouse,
        _ => null,
    };
}
