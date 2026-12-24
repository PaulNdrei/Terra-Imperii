using System.Runtime.CompilerServices;
using Terra.Play.Build;
using Terra.Play.Cities;
using Terra.Play.Keys;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Knowledge;
using Terra.Sim.Notices;

namespace Terra.Play.Words;

/// <summary>One goal: a number of ready buildings, or the wood for the winter.</summary>
/// <param name="Name">The key of the texts is <c>goal.</c> and this name.</param>
/// <param name="Count">How many ready buildings of these types.</param>
/// <param name="Types">Any of them counts. It is empty for the goal of the wood.</param>
public sealed record Goal(string Name, int Count, params BuildingType[] Types)
{
    /// <summary>The buildings that its own text names.</summary>
    public IReadOnlyList<BuildingType> Names { get; init; } = Types;

    /// <summary>Its own text names a building that these people lack, so a general one takes its place.</summary>
    public bool IsGeneral { get; init; }
}

/// <summary>
/// Calm goals after the first hints, from water to a good life. They read the world, so a player can do them in
/// another order, and a loaded game goes on in the right place. Nothing bad happens without them.
/// </summary>
public static class Goals
{
    private const string Winter = "Winter";
    private const string School = "School";
    private const int LastCall = 60 * World.TicksPerSecond;

    // The goals of the food chain. Another workplace in the chain of a people gets the general text.
    private static readonly Goal[] OfFood =
    [
        new("Mill", 1, BuildingType.Mill) { Names = [BuildingType.Farm, BuildingType.Mill] },
        new("Bakery", 1, BuildingType.Bakery) { Names = [BuildingType.Mill, BuildingType.Well, BuildingType.Bakery] },
    ];

    private static readonly Goal[] OfLife =
    [
        new("Quarry", 1, BuildingType.Quarry), new("Store", 2, BuildingType.Store),
        new("Homes", 5, BuildingType.Hut, BuildingType.BrickHouse) { Names = [BuildingType.Hut] }, new(Winter, 0), new(School, 1, BuildingType.School),
        new("GoodLife", 1, BuildingType.Temple, BuildingType.Market),
    ];

    private static readonly ConditionalWeakTable<PeopleKind, IReadOnlyList<Goal>> Known = [];

    /// <summary>The goals of the people of this city. They never name a building that these people lack.</summary>
    public static IReadOnlyList<Goal> Steps(World world) => Known.GetValue(Culture.PeopleOf(world), Make);

    private static List<Goal> Make(PeopleKind people)
    {
        // The village starts with a farm.
        var food = people.FoodChain.Where(type => type != BuildingType.Farm)
            .Select(type => OfFood.FirstOrDefault(goal => goal.Types.Contains(type)) ?? new($"{type}", 1, type) { IsGeneral = true });
        List<Goal> steps = [];
        foreach (var goal in food.Prepend(new("Well", 1, BuildingType.Well)).Concat(OfLife))
        {
            BuildingType[] types = [.. goal.Types.Where(people.Builds)];

            // A place that cooks and also makes the life good is one goal and not two.
            if (goal.Name == Winter || (types.Length > 0 && !steps.Any(step => types.All(step.Types.Contains))))
            {
                steps.Add(goal with { Types = types, IsGeneral = goal.IsGeneral || !goal.Names.All(people.Builds) });
            }
        }
        return steps;
    }

    /// <summary>The goal of the wood is the next one from the first summer until the first winter. Then it is too late.</summary>
    public static bool IsTimeForWood(World world) => world.Now is >= Calendar.TicksPerDay and < 3 * Calendar.TicksPerDay;

    /// <summary>The last minute of the autumn. Before it, a new site can still take the wood.</summary>
    public static bool IsLastCallForWood(World world) => IsTimeForWood(world) && world.Now >= (3 * Calendar.TicksPerDay) - LastCall;

    public static bool IsWood(World world, int step) => Steps(world)[step].Name == Winter;

    /// <summary>
    /// The goal waits, so the wishes of the people have their time. The city must learn something first, and that can take
    /// an hour. Or it is a school in the first spring: nobody speaks of the winter then, and a school takes wood.
    /// </summary>
    internal static bool IsLater(World world, int step) => Steps(world)[step] is { Types.Length: > 0 } goal
        && ((goal.Name == School && world.Now < Calendar.TicksPerDay)
            || goal.Types.All(type => KnowledgeRules.Check(world, type, Ownership.FirstCity) == Refusal.NotKnown));

    public static bool IsDone(World world, int step) => Steps(world)[step] is var goal && goal.Name == Winter
        ? Spare(world) >= Logs(world)
        : Ready(world, goal) >= goal.Count;

    /// <summary>What the player should do now for this goal: place it, wait for it, or bring people to it.</summary>
    public static string Words(World world, Texts texts, int step)
    {
        var goal = Steps(world)[step];
        if (goal.Name == Winter)
        {
            // A ready camp only needs people. Without it, the player must build one first.
            var camps = world.Ours<Building>().Where(item => item.Component.Type == BuildingType.WoodCamp).ToArray();
            var hasTrees = RuleNotices.Find(world, NoticeKind.NoTrees) is not { Severity: Severity.Warning };
            var key = hasTrees && camps.Any(item => !world.Has<Site>(item.Entity)) ? "goal.Winter" : camps.Any(item => world.Has<Site>(item.Entity)) ? "goal.Winter.site" : "goal.Winter.camp";
            return texts[key, Logs(world), Pantry.LogsPerWinterDay, Spare(world)];
        }
        var sites = world.Ours<Building>().Where(item => goal.Types.Contains(item.Component.Type) && world.Has<Site>(item.Entity)).ToArray();
        if (sites.Length == 0)
        {
            // With only the market learned, the text must not send the player to a temple that is closed.
            BuildingType[] open = [.. goal.Names.Where(type => KnowledgeRules.Check(world, type, Ownership.FirstCity) != Refusal.NotKnown)];
            return goal.IsGeneral ? General(texts, goal.Types) : open.Length > 0 && open.Length < goal.Names.Count ? General(texts, open) : texts[$"goal.{goal.Name}", goal.Count, Ready(world, goal)];
        }
        var (site, building) = sites[0];
        var needs = sites.Any(item => Construction.CanBuild(world, item.Entity)) ? "" : BuildingWords.StillNeeds(world, texts, site);
        var name = BuildingWords.Name(world, texts, building);
        if (needs.Length == 0)
        {
            return texts["goal.building", name];
        }
        var (wait, goods) = SiteWords.Waits(world, texts, site);
        return texts[$"notice.{wait}", name, goods];
    }

    /// <summary>The short name, for the moment when it is done.</summary>
    public static string Name(World world, Texts texts, int step) => Steps(world)[step] is var goal && texts.Has($"goal.{goal.Name}.name")
        ? texts[$"goal.{goal.Name}.name"]
        : texts[$"building.{goal.Types[0]}"];

    // Any of these buildings, with the page of the menu and the key of the first one.
    private static string General(Texts texts, BuildingType[] types)
    {
        var isLater = BuildMenu.Pages[0].Entries.All(entry => entry.Design != types[0]);
        return texts[isLater ? "goal.general.later" : "goal.general", string.Join(", ", types.Select(type => texts[$"building.{type}"])), texts.KeyOf(KeyActions.Of(types[0])!)];
    }

    /// <summary>How much of the goal is done, from 0 to 1.</summary>
    public static float Share(World world, int step) => Math.Min(1, Steps(world)[step] is { Count: > 0 } goal
        ? Ready(world, goal) / (float)goal.Count
        : Spare(world) / (float)Math.Max(1, Logs(world)));

    private static int Logs(World world) => world.Ours<Household>().Count * Pantry.LogsPerWinterDay;

    // The wood that stays when each site has what it needs.
    private static int Spare(World world) =>
        Math.Max(0, Pantry.Wood(world) - world.Ours<Site>().Sum(item => Storage.Room(world, item.Entity, Good.Wood)));

    private static int Ready(World world, Goal goal) =>
        world.Ours<Building>().Count(item => goal.Types.Contains(item.Component.Type) && Storage.IsReady(world, item.Entity));
}

/// <summary>
/// The goals of one game. It remembers the ones that are done: the winter burns the wood of a goal, and the goal must
/// not come back.
/// </summary>
public sealed class GoalList
{
    private readonly HashSet<int> _done = [];
    private bool _hasSaidWood;
    private bool _hasLooked;

    /// <summary>The number of the goal to show, or -1 when all are done.</summary>
    public int Current { get; private set; } = -1;

    /// <summary>The number of goals that are done.</summary>
    public int Done => _done.Count;

    /// <summary>Nothing is left. A goal that waits for knowledge is not over, so nobody says yet that the life is good.</summary>
    public bool IsOver { get; private set; }

    /// <summary>Looks at the world. It gives the goal that the player reached now, or -1.</summary>
    public int Update(World world)
    {
        var reached = Current >= 0 && !Goals.IsWood(world, Current) && Goals.IsDone(world, Current) ? Current : -1;
        var next = -1;

        // What is done at the first look is old: a loaded game must not give its good news again.
        var isOld = !_hasLooked;
        _hasLooked = true;
        for (var i = 0; i < Goals.Steps(world).Count; i++)
        {
            if (Goals.IsWood(world, i))
            {
                if (!Goals.IsTimeForWood(world))
                {
                    continue;
                }
                if (!Goals.IsDone(world, i))
                {
                    // The cold does not wait for a mill. The goal comes back when a site takes the wood.
                    _done.Remove(i);
                    next = i;
                    break;
                }

                if (!Goals.IsLastCallForWood(world))
                {
                    continue;
                }

                // The wood goes up and down, so the good news comes once.
                _done.Add(i);
                reached = _hasSaidWood || isOld || reached >= 0 ? reached : i;
                _hasSaidWood = true;
            }
            else if (Goals.IsDone(world, i))
            {
                _done.Add(i);
            }
            else if (next < 0 && !_done.Contains(i) && !Goals.IsLater(world, i))
            {
                next = i;
            }
        }
        Current = next;
        IsOver = next < 0 && !Enumerable.Range(0, Goals.Steps(world).Count).Any(step => !_done.Contains(step) && Goals.IsLater(world, step));
        return reached;
    }
}
