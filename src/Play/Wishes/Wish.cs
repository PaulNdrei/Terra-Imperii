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
public sealed record PeopleWish(BuildingType Build, int Asker, IReadOnlyList<int> Homes, Building Place) : Wish
{
    // The homes look around once in a minute.
    private const int Patience = 700;

    public override string Key => KeyOf(Build);

    public static string KeyOf(BuildingType build) => $"people:{build}";

    /// <summary>The buildings of this kind that stood here before the wish. They are never the gift.</summary>
    public IReadOnlyList<int> Old { get; init; } = [];

    /// <summary>The sites and the ready buildings that will help enough of these homes.</summary>
    public IReadOnlyList<int> Good { get; init; } = [];

    /// <summary>The new buildings that help too few of these homes. Several of them together can still be the gift.</summary>
    public IReadOnlyList<int> Small { get; init; } = [];

    /// <summary>The building that is ready for them, while the families do not use it yet, or 0.</summary>
    public int New { get; init; }

    private long NewAt { get; init; }

    /// <summary>Some buildings of this kind are new, and nobody measured the way to them yet.</summary>
    public bool HasUnknown(World world) => Unknown(world).Any();

    /// <summary>The same wish, and it knows which new buildings help. The walk is slow to measure, so give it a copy of the world.</summary>
    public PeopleWish Judge(World world)
    {
        var unknown = Unknown(world).Select(item => (item.Entity.Id, IsGood: PeopleWishes.CountHelped(world, item.Component, Homes) >= Needed(world))).ToArray();
        return this with
        {
            Good = [.. Good, .. unknown.Where(item => item.IsGood).Select(item => item.Id)],
            Small = [.. Small, .. unknown.Where(item => !item.IsGood).Select(item => item.Id)],
        };
    }

    /// <summary>This wish with what the other one measured in the meantime.</summary>
    public PeopleWish With(PeopleWish judged) => this with
    {
        Good = [.. Good, .. judged.Good.Where(id => !Good.Contains(id) && !Small.Contains(id))],
        Small = [.. Small, .. judged.Small.Where(id => !Good.Contains(id) && !Small.Contains(id))],
    };

    private IEnumerable<(Entity Entity, Building Component)> Unknown(World world) => world.Ours<Building>().Where(item =>
        item.Component.Type == Build && !Old.Contains(item.Entity.Id) && !Good.Contains(item.Entity.Id) && !Small.Contains(item.Entity.Id));

    /// <summary>The same wish after a look at the world. A new building gets time, because families need a moment to use it.</summary>
    public PeopleWish Look(World world)
    {
        var isDone = IsDone(world);
        var ready = PeopleWishes.Ready(world, Build).Where(item => Good.Contains(item.Entity.Id) || (isDone && Small.Contains(item.Entity.Id)))
            .OrderBy(item => Build == BuildingType.BrickHouse && world.Has<Household>(item.Entity)).Select(item => item.Entity.Id).LastOrDefault();
        if (ready != New)
        {
            return this with { New = ready, NewAt = world.Now };
        }
        var isUsed = Build != BuildingType.BrickHouse || world.Has<Household>(new(ready));

        // Too few of these homes use it, so they still wish for one.
        return ready != 0 && isUsed && !isDone && world.Now - NewAt > Patience ? this with { Small = [.. Small, ready], Good = [.. Good.Where(id => id != ready)], New = 0 } : this;
    }

    /// <summary>Enough homes have it. A player who chooses another place helps other homes, so half of them is enough.</summary>
    public bool IsDone(World world) => Served(world) >= Needed(world);

    /// <summary>Nobody who asked for it lives here any more.</summary>
    /// <remarks>A better home can take the place of the old one, so there only the people count.</remarks>
    public bool IsGone(World world) => Build == BuildingType.BrickHouse
        ? New == 0 && Site(world) is null && !PeopleWishes.HasSimpleLife(world)
        : !Homes.Any(home => world.Has<Household>(new(home)));

    /// <summary>Everybody who asked is hungry, cold or ill now. The warnings speak then, and the wish comes back later.</summary>
    public bool IsQuiet(World world) => PeopleWishes.AreAllInTrouble(world, Homes);

    /// <summary>The person who speaks. When the first one is gone, a neighbor speaks. It is 0 when nobody is left.</summary>
    public int Speaker(World world) => Lives(world, Asker)
        ? Asker
        : world.Ours<Resident>().Where(item => Homes.Contains(item.Component.Home) && Lives(world, item.Entity.Id)).Select(item => item.Entity.Id).FirstOrDefault();

    /// <summary>The site of the player that will help these homes, or null.</summary>
    public Entity? Site(World world) => world.Ours<Building>()
        .Where(item => item.Component.Type == Build && world.Has<Site>(item.Entity) && Good.Contains(item.Entity.Id))
        .OrderByDescending(item => Built(world, item.Entity)).Select(item => (Entity?)item.Entity).FirstOrDefault();

    /// <summary>The ready building that the people wished for, or null.</summary>
    public Building? Gift(World world) => world.TryGet<Building>(new(New), out var building) ? building : null;

    /// <summary>The building can stand there now, it already grows, or it is ready.</summary>
    public bool IsPossible(World world) => New != 0 || HasUnknown(world) || Site(world) is not null || Placement.Check(world, Place, Ownership.FirstCity) == Refusal.None;

    // The last step is the family that has it, so a site never fills the bar.
    public override float Share(World world)
    {
        var served = Math.Clamp(Served(world) / (float)Needed(world), 0, 1);
        if (New != 0)
        {
            return Math.Max(served, 0.9f);
        }
        return Site(world) is { } site ? Math.Max(served, Built(world, site) * 0.9f) : served;
    }

    private int Needed(World world) =>
        Build == BuildingType.BrickHouse ? 1 : Math.Max(1, (Homes.Count(home => world.Has<Household>(new(home))) + 1) / 2);

    private int Served(World world) => Build == BuildingType.BrickHouse
        ? PeopleWishes.Ready(world, Build).Count(item => !Old.Contains(item.Entity.Id) && world.Has<Household>(item.Entity))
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
