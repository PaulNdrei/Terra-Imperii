namespace Terra.Sim.Cities;

/// <summary>
/// One version of the intelligence that leads a city: a row of numbers for <see cref="MayorSystem"/>. A row that played in
/// the league never changes. So a new number gets a value here that keeps the old rows as they were.
/// </summary>
/// <param name="name">The name in the league, such as <c>mayor-1</c>.</param>
public sealed class Mayor(string name)
{
    public string Name => name;

    /// <summary>The ticks between two decisions.</summary>
    public int Interval { get; init; } = 400;

    /// <summary>With so many beds, the city stops to grow.</summary>
    public int MostBeds { get; init; } = 66;

    /// <summary>The free beds that it wants for new families.</summary>
    public int SpareBeds { get; init; } = 5;

    // For so many people there is one more of each.
    public int PeoplePerFarm { get; init; } = 18;

    /// <summary>The last step from the grain to the meal, such as a bakery.</summary>
    public int PeoplePerKitchen { get; init; } = 45;

    public int PeoplePerStore { get; init; } = 45;

    public int PeoplePerWell { get; init; } = 30;

    /// <summary>Only while the wood is short.</summary>
    public int PeoplePerCamp { get; init; } = 20;

    // The city builds these only with more people than this.
    public int MarketAbove { get; init; } = 40;

    public int TempleAbove { get; init; } = 45;

    public int BrickHouseAbove { get; init; } = 40;

    /// <summary>The wood that stays for the next camp.</summary>
    public int WoodReserve { get; init; } = 6;

    /// <summary>With a smaller part of the usual wood, the wood is short. In percent.</summary>
    public int LittleWood { get; init; } = 75;

    /// <summary>It digs a canal to a field that is too dry.</summary>
    public bool DigsCanals { get; init; }

    /// <summary>
    /// The soil that feeds one person: the sum of the fertility of the cells, each with its usual water. A field that feeds
    /// fewer people than <see cref="PeoplePerFarm"/> counts only for those. Good soil never counts for more, because the
    /// farmers have no time for more. With 0, the mayor counts the farms and does not look at their soil.
    /// </summary>
    public int SoilPerPerson { get; init; }

    /// <summary>
    /// A new building is only a little farther from the stores on foot than it looks: this much, at most. 10 is one cell of
    /// flat grass. A camp may be so much farther than its trees, and a building near the middle so much farther than the
    /// edge of the town. When no place is so near, the mayor takes a farther one. The camp and the quarry also look for the
    /// shortest walk. With 0, the mayor counts only the straight line, and that can lead over a river.
    /// </summary>
    public int MostDetour { get; init; }
}

/// <summary>All versions of the intelligence. The old ones stay, so that a new one can play against them.</summary>
public static class Mayors
{
    /// <summary>The oldest version comes first.</summary>
    public static IReadOnlyList<Mayor> All { get; } =
    [
        new("mayor-1"),
        new("mayor-2") { DigsCanals = true },
        new("mayor-3") { DigsCanals = true, SoilPerPerson = 130 },
        new("mayor-4") { DigsCanals = true, SoilPerPerson = 130, MostDetour = 200 },
    ];

    /// <summary>The version that leads the neighbors in the game.</summary>
    public static Mayor Now { get; } = All.Single(mayor => mayor.Name == "mayor-4");
}
