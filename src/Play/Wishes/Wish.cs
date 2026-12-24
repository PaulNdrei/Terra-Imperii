using Terra.Play.Achievements;
using Terra.Play.Cities;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Moods;

namespace Terra.Play.Wishes;

/// <summary>Something that the player can do next. It has no clock and no punishment.</summary>
public abstract record Wish
{
    /// <summary>The same key means the same wish, also when its numbers change. The save keeps it.</summary>
    public abstract string Key { get; }

    /// <summary>How much of it is done, from 0 to 1.</summary>
    public abstract float Share(World world);
}

/// <summary>The achievement of a branch that is nearest to its end.</summary>
public sealed record AchievementWish(AchievementLine Line) : Wish
{
    public override string Key => KeyOf(Line);

    public static string KeyOf(AchievementLine line) => $"{line.Achievement}";

    public override float Share(World world) => Line.Share;
}

/// <summary>Some families lack a good reason for their mood, and one building gives it.</summary>
/// <param name="Build">The building that would give it.</param>
/// <param name="Asker">The person who speaks for them.</param>
/// <param name="Homes">The homes that lack it. A building at <paramref name="Place"/> helps each of them.</param>
/// <param name="Place">A place where it fits. The player can choose another one.</param>
/// <param name="Before">The families that lived in a comfortable home when the wish came.</param>
public sealed record PeopleWish(BuildingType Build, int Asker, IReadOnlyList<int> Homes, Building Place, int Before) : Wish
{
    public override string Key => $"people:{Build}";

    /// <summary>Enough homes have it. A player who chooses another place helps other homes, so half of them is enough.</summary>
    public bool IsDone(World world) => Served(world) >= Needed(world);

    /// <summary>Nobody who asked for it lives here any more.</summary>
    public bool IsGone(World world) => !Homes.Any(home => world.Has<Household>(new(home)));

    /// <summary>The person who speaks. When the first one is gone, a neighbor speaks. It is 0 when nobody is left.</summary>
    public int Speaker(World world) => Lives(world, Asker)
        ? Asker
        : world.Ours<Resident>().Where(item => Homes.Contains(item.Component.Home) && Lives(world, item.Entity.Id)).Select(item => item.Entity.Id).FirstOrDefault();

    /// <summary>The site of the player that will help these homes, or null.</summary>
    public Entity? Site(World world) => world.Ours<Building>()
        .Where(item => item.Component.Type == Build && world.Has<Site>(item.Entity) && PeopleWishes.CanHelp(world, item.Component, Homes))
        .OrderByDescending(item => Built(world, item.Entity)).Select(item => (Entity?)item.Entity).FirstOrDefault();

    /// <summary>The newest ready building that helps these homes, or null.</summary>
    public Building? Gift(World world) => world.Ours<Building>()
        .LastOrDefault(item => item.Component.Type == Build && Storage.IsReady(world, item.Entity) && PeopleWishes.CanHelp(world, item.Component, Homes)).Component;

    /// <summary>The building can stand there now, or it already grows.</summary>
    public bool IsPossible(World world) => Site(world) is not null || Placement.Check(world, Place, Ownership.FirstCity) == Refusal.None;

    // The last step is the family that has it, so a site never fills the bar.
    public override float Share(World world)
    {
        var served = Math.Clamp(Served(world) / (float)Needed(world), 0, 1);
        return Site(world) is { } site ? Math.Max(served, Built(world, site) * 0.9f) : served;
    }

    private int Needed(World world) =>
        Build == BuildingType.BrickHouse ? 1 : Math.Max(1, (Homes.Count(home => world.Has<Household>(new(home))) + 1) / 2);

    private int Served(World world) => Build == BuildingType.BrickHouse
        ? PeopleWishes.InComfort(world) - Before
        : Homes.Count(home => world.TryGet<Household>(new(home), out var household) && PeopleWishes.Has(household, Build));

    private static bool Lives(World world, int person) => world.Has<Citizen>(new(person)) && !world.Has<Leaving>(new(person));

    // Half of it are the goods, and half is the work.
    private static float Built(World world, Entity site)
    {
        var cost = world.Get<Building>(site).Kind.Cost.Total;
        var held = world.TryGet<Stock>(site, out var stock) ? stock.Held.Total : 0;
        return (Math.Min(1, held / (float)Math.Max(1, cost)) + (Construction.Progress(world, site) / 1000f)) / 2;
    }
}
