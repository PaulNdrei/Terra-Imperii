using Terra.Sim.Buildings;

namespace Terra.Play.Build;

/// <summary>The model file of each building. Another civilization will have another list.</summary>
public static class ModelNames
{
    public static string Of(BuildingType type) => type switch
    {
        BuildingType.Hut => "hut",
        BuildingType.Store => "store",
        BuildingType.WoodCamp => "wood-camp",
        BuildingType.Quarry => "quarry",
        BuildingType.Farm => "farm-house",
        BuildingType.Mill => "mill",
        BuildingType.Bakery => "bakery",
        BuildingType.Well => "well",
        BuildingType.BrickHouse => "brick-house",
        BuildingType.Temple => "temple",
        BuildingType.Market => "market-stalls",
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, "It has no model."),
    };
}
