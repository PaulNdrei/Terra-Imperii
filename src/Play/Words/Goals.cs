using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Goods;

namespace Terra.Play.Words;

/// <summary>
/// Calm goals after the first hints, from water to bread and stone. They read the world, so a player can do them in
/// another order, and a loaded game goes on in the right place. Nothing bad happens without them.
/// </summary>
public static class Goals
{
    /// <summary>Each goal is a number of ready buildings of one type.</summary>
    public static readonly IReadOnlyList<(BuildingType Type, int Count)> Steps =
    [
        (BuildingType.Well, 1), (BuildingType.Mill, 1), (BuildingType.Bakery, 1), (BuildingType.Quarry, 1), (BuildingType.Store, 2),
    ];

    /// <summary>The number of the first goal that is not done, or -1 when all are done.</summary>
    public static int Current(World world)
    {
        for (var i = 0; i < Steps.Count; i++)
        {
            if (!IsDone(world, i))
            {
                return i;
            }
        }
        return -1;
    }

    public static bool IsDone(World world, int step) =>
        world.All<Building>().Count(item => item.Component.Type == Steps[step].Type && Storage.IsReady(world, item.Entity)) >= Steps[step].Count;

    /// <summary>What the player should do now for this goal: place it, wait for it, or bring people to it.</summary>
    public static string Words(World world, Texts texts, int step)
    {
        var type = Steps[step].Type;
        var name = texts[$"building.{type}"];
        var sites = world.All<Building>().Where(item => item.Component.Type == type && world.Has<Site>(item.Entity)).Select(item => item.Entity).ToArray();
        if (sites.Length == 0)
        {
            return texts[$"goal.{type}", name];
        }
        var needs = sites.Any(site => Construction.CanBuild(world, site)) ? "" : BuildingWords.StillNeeds(world, texts, sites[0]);
        return needs.Length > 0 ? texts["notice.site-waits", name, needs] : texts["goal.building", name];
    }
}
