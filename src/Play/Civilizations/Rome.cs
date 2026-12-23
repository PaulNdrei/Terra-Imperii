using Terra.Sim.Buildings;

namespace Terra.Play.Civilizations;

internal static class Rome
{
    public static readonly CivilizationKind Kind = new(
        new Dictionary<BuildingType, string>
        {
            [BuildingType.Hut] = "hut",
            [BuildingType.Store] = "store",
            [BuildingType.WoodCamp] = "wood-camp",
            [BuildingType.Quarry] = "quarry",
            [BuildingType.Farm] = "farm-house",
            [BuildingType.Mill] = "mill",
            [BuildingType.Bakery] = "bakery",
            [BuildingType.Well] = "well",
            [BuildingType.BrickHouse] = "brick-house",
            [BuildingType.Temple] = "temple",
            [BuildingType.Market] = "market-stalls",
        },
        new(
            NameRule.Family,
            ["Livia", "Julia", "Claudia", "Aurelia", "Octavia", "Marcia", "Cornelia", "Flavia", "Antonia", "Valeria", "Lucia", "Tullia", "Sabina", "Drusilla", "Fabia", "Servilia"],
            ["Marcus", "Lucius", "Gaius", "Titus", "Quintus", "Publius", "Aulus", "Decimus", "Servius", "Tiberius", "Gnaeus", "Manius", "Sextus", "Appius", "Cassius", "Varro"])
        {
            Families = ["Fabricia", "Sergia", "Horatia", "Cloelia", "Curtia", "Aemilia", "Tarquitia", "Naevia", "Caelia", "Vibia", "Otacilia"],
        },
        "roman")
    {
        Clothes = Clothes.Roman,

        // Marble, bronze and terracotta.
        Palette = new("f4eddf", "e2d6c0", "a9773a", "e0b468", "6b4520", "b4512f", "8a3a20", "3b271a", "6e5642"),
        Frame = Frame.Meander,
        Horn = Horn.Cornu,
    };
}
