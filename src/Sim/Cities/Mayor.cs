using Terra.Sim.Cities.Planning;

namespace Terra.Sim.Cities;

/// <summary>
/// One version of the intelligence that leads a city: a row of numbers for <see cref="MayorSystem"/>. A row that played in
/// the league never changes. So a new number gets a value here that keeps the old rows as they were.
/// </summary>
/// <param name="name">The name in the league, such as <c>mayor-1</c>.</param>
public sealed class Mayor(string name)
{
    public string Name => name;

    /// <summary>
    /// How it plans. Without it, the city builds the first thing that is missing, as the first version did, and only then
    /// it reads the numbers for people below.
    /// </summary>
    public Plans? Plans { get; init; }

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
}

/// <summary>All versions of the intelligence. The old ones stay, so that a new one can play against them.</summary>
public static class Mayors
{
    /// <summary>The oldest version comes first.</summary>
    public static IReadOnlyList<Mayor> All { get; } =
    [
        new("mayor-1"),
        new("mayor-2-easy")
        {
            Interval = 1_500,
            SpareBeds = 4,
            Plans = PlanTable.Usual with { Forgets = 50 },
        },
        new("mayor-2-normal")
        {
            Interval = 600,
            SpareBeds = 6,
            Plans = PlanTable.Usual with { DaysAhead = 1, Forgets = 20, RoadFrom = 500 },
        },
        new("mayor-2-hard")
        {
            Interval = 300,
            MostBeds = 70,
            SpareBeds = 10,
            Plans = PlanTable.Usual with { DaysAhead = 2, Sites = 2, RoadFrom = 350, BetterHomesFrom = 4 },
        },
        new("mayor-2-very-hard")
        {
            Interval = 100,
            MostBeds = 70,
            SpareBeds = 15,
            Plans = PlanTable.Usual with { DaysAhead = 4, Sites = 3, RoadFrom = 250, BetterHomesFrom = 2 },
        },
    ];

    /// <summary>The version that leads the neighbors in the game.</summary>
    public static Mayor Now { get; } = All.Single(mayor => mayor.Name == "mayor-1");
}
