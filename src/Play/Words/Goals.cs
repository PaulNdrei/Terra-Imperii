using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Homes;

namespace Terra.Play.Words;

/// <summary>One goal: a number of ready buildings, or the wood for the winter.</summary>
/// <param name="Name">The key of the texts is <c>goal.</c> and this name.</param>
/// <param name="Count">How many ready buildings of these types.</param>
/// <param name="Types">Any of them counts. It is empty for the goal of the wood.</param>
public sealed record Goal(string Name, int Count, params BuildingType[] Types);

/// <summary>
/// Calm goals after the first hints, from water to a good life. They read the world, so a player can do them in
/// another order, and a loaded game goes on in the right place. Nothing bad happens without them.
/// </summary>
public static class Goals
{
    private const string Winter = "Winter";

    public static readonly IReadOnlyList<Goal> Steps =
    [
        new("Well", 1, BuildingType.Well), new("Mill", 1, BuildingType.Mill), new("Bakery", 1, BuildingType.Bakery),
        new("Quarry", 1, BuildingType.Quarry), new("Store", 2, BuildingType.Store),
        new("Homes", 5, BuildingType.Hut, BuildingType.BrickHouse), new(Winter, 0),
        new("GoodLife", 1, BuildingType.Temple, BuildingType.Market),
    ];

    /// <summary>
    /// The number of the first goal that is not done, or -1 when all are done. A fire burns the wood of a goal, so the
    /// screen never looks before the last goal that it showed (<paramref name="from"/>).
    /// </summary>
    public static int Current(World world, int from = 0)
    {
        for (var i = Math.Max(0, from); i < Steps.Count; i++)
        {
            if (!IsDone(world, i) && !IsOver(world, i))
            {
                return i;
            }
        }
        return -1;
    }

    public static bool IsDone(World world, int step) => Steps[step] is var goal && goal.Name == Winter
        ? Pantry.FuelDays(world) >= 100
        : Ready(world, goal) >= goal.Count;

    /// <summary>What the player should do now for this goal: place it, wait for it, or bring people to it.</summary>
    public static string Words(World world, Texts texts, int step)
    {
        var goal = Steps[step];
        if (goal.Name == Winter)
        {
            return texts["goal.Winter", world.All<Household>().Count * Pantry.LogsPerWinterDay, Pantry.Wood(world)];
        }
        var sites = world.All<Building>().Where(item => goal.Types.Contains(item.Component.Type) && world.Has<Site>(item.Entity)).ToArray();
        if (sites.Length == 0)
        {
            return texts[$"goal.{goal.Name}", goal.Count, Ready(world, goal)];
        }
        var (site, building) = sites[0];
        var needs = sites.Any(item => Construction.CanBuild(world, item.Entity)) ? "" : BuildingWords.StillNeeds(world, texts, site);
        var name = texts[$"building.{building.Type}"];
        return needs.Length > 0 ? texts["notice.site-waits", name, needs] : texts["goal.building", name];
    }

    /// <summary>The short name, for the moment when it is done.</summary>
    public static string Name(Texts texts, int step) =>
        Steps[step] is { Count: > 0, Types: [var type] } ? texts[$"building.{type}"] : texts[$"goal.{Steps[step].Name}.name"];

    // Nobody can prepare for a winter that is already here.
    private static bool IsOver(World world, int step) =>
        Steps[step].Name == Winter && world.Now >= Calendar.TicksPerYear - Calendar.TicksPerDay;

    private static int Ready(World world, Goal goal) =>
        world.All<Building>().Count(item => goal.Types.Contains(item.Component.Type) && Storage.IsReady(world, item.Entity));
}
