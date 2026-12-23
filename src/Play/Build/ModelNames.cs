using Terra.Play.Civilizations;
using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;

namespace Terra.Play.Build;

/// <summary>The model file of each building. The definition of each civilization has its own list.</summary>
public static class ModelNames
{
    private static readonly IReadOnlyDictionary<BuildingType, string>[] Known =
        [.. Enum.GetValues<Civilization>().Select(civilization => CivilizationKinds.Filled(civilization).Models)];

    /// <summary>The model of the civilization, or the Roman one while it has none.</summary>
    public static string Of(BuildingType type, Civilization builders) => Known[(int)builders].TryGetValue(type, out var name)
        ? name
        : throw new ArgumentOutOfRangeException(nameof(type), type, "It has no model.");
}
