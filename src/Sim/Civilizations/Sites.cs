using Terra.Sim.Buildings;

namespace Terra.Sim.Civilizations;

/// <summary>
/// The buildings of a civilization that need another site than the shared one: the cells along the front, and the cells
/// from the front to the back. All other numbers are the same, because the work is the same.
/// </summary>
internal static class Sites
{
    private static readonly Dictionary<BuildingType, (int Width, int Depth)> Egypt = new()
    {
        [BuildingType.Hut] = (4, 4),
        [BuildingType.Store] = (7, 6),
        [BuildingType.Bakery] = (6, 5),

        // The shaduf and its garden belong to the well.
        [BuildingType.Well] = (4, 3),

        // A villa with its walled garden.
        [BuildingType.BrickHouse] = (7, 9),
        [BuildingType.Temple] = (5, 8),
    };

    public static BuildingKind Fit(BuildingKind kind, BuildingType type, Civilization civilization) =>
        Of(civilization).TryGetValue(type, out var site) ? kind with { Width = site.Width, Depth = site.Depth } : kind;

    private static Dictionary<BuildingType, (int Width, int Depth)> Of(Civilization civilization) => civilization switch
    {
        Civilization.Egypt => Egypt,
        _ => [],
    };
}
