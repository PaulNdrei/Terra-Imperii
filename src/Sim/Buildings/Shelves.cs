using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Work;

namespace Terra.Sim.Buildings;

/// <summary>What the player fixed for the goods of one building. Without it, each good has the numbers of the city.</summary>
/// <param name="Own">One for each good with numbers of the player, and zero for all others.</param>
/// <param name="Least">Below it, somebody brings the good.</param>
/// <param name="Most">The building takes no more. A number over its room means "as much as fits".</param>
public sealed record Shelves(Amounts Own, Amounts Least, Amounts Most)
{
    internal static Shelves None { get; } = new(Amounts.Empty, Amounts.Empty, Amounts.Empty);

    internal bool Has(Good good) => Own[good] > 0;

    internal Shelves With(Good good, int least, int most) =>
        new(Own.With(good, 1 - Own[good]), Least.With(good, least - Least[good]), Most.With(good, most - Most[good]));

    internal Shelves Without(Good good) => new(Own.With(good, -Own[good]), Least.With(good, -Least[good]), Most.With(good, -Most[good]));
}

/// <summary>The two numbers of one good in one place. Every place has them: a store, a workshop, a site and a home.</summary>
/// <param name="least">Below it, somebody brings the good. It is zero when nobody brings it on purpose.</param>
/// <param name="most">The place takes no more.</param>
/// <param name="room">What fits in the place.</param>
/// <param name="isOwn">The player chose the numbers.</param>
public readonly struct Shelf(int least, int most, int room, bool isOwn)
{
    public int Least => least;

    public int Most => most;

    public int Room => room;

    public bool IsOwn => isOwn;
}

/// <summary>
/// Reads and changes the least and the most of each place. A least calls goods, and it never holds them back: a home, a site
/// and a workshop can always take from a store. So no number of the player stops a family or a building.
/// </summary>
public static class ShelfRules
{
    /// <summary>The largest number in an order. It means "as much as fits", also when the store gets more room later.</summary>
    public const int AsMuchAsFits = 1_000;

    public static Shelf Of(World world, Entity place, Good good)
    {
        var (room, most) = (Storage.Capacity(world, place, good), Storage.Limit(world, place, good));
        var isOwn = Own(world, place, good) is not null;
        if (world.TryGet<Household>(place, out var household))
        {
            return new(Pantry.Least(household, good, world.Now), most, room, false);
        }
        var least = world.Has<Site>(place) ? most
            : Storage.IsStore(world, place) ? (isOwn ? Least(world, place, good) : Supply.Part(world, place, good))
            : Storage.IsMade(world, place, good) ? 0
            : Least(world, place, good);
        return new(Math.Min(least, most), most, room, isOwn);
    }

    /// <summary>
    /// The player can fix the numbers: for each good of a store, and for what a workshop needs and makes. The tools and the arms
    /// belong to the people who work there, and what lies in a home is private.
    /// </summary>
    public static bool CanChoose(World world, Entity place, Good good) =>
        good != Good.None && world.TryGet<Building>(place, out var building) && Storage.IsReady(world, place) && Storage.Capacity(world, place, good) > 0
            && (building.Kind.ShelfLimit > 0 || building.Kind.Recipe?.In[good] > 0 || Storage.IsMade(world, place, good));

    /// <summary>The numbers of the player for this good, or null.</summary>
    internal static (int Least, int Most)? Own(World world, Entity place, Good good) =>
        world.TryGet<Shelves>(place, out var own) && own.Has(good) ? (own.Least[good], own.Most[good]) : null;

    /// <summary>The least that is certain with no look at the city: a number of the player, or the whole room of a workshop.</summary>
    internal static int Least(World world, Entity place, Good good)
    {
        // A workshop always gets what one piece of work needs. Else a small number would stop it for ever.
        var need = world.Get<Building>(place).Kind.Recipe?.In[good] ?? 0;
        return Own(world, place, good) is { } own ? Math.Min(Math.Max(own.Least, need), Storage.Limit(world, place, good))
            : Storage.IsStore(world, place) ? 0
            : Storage.Limit(world, place, good);
    }

    internal static Refusal Choose(World world, Entity place, Good good, (int Least, int Most)? numbers, bool isForAll)
    {
        if (!world.TryGet<Building>(place, out var building))
        {
            return Refusal.Gone;
        }
        if (!CanChoose(world, place, good))
        {
            return Refusal.WrongPlace;
        }
        var places = isForAll
            ? Ownership.All<Building>(world, Ownership.Of(world, place)).Where(item => item.Component.Role == building.Role && CanChoose(world, item.Entity, good)).Select(item => item.Entity).ToArray()
            : [place];
        foreach (var one in places)
        {
            var before = world.TryGet<Shelves>(one, out var own) ? own : Shelves.None;
            var after = numbers is { } now ? before.With(good, now.Least, now.Most) : before.Without(good);
            if (after.Own.Total > 0)
            {
                world.Set(one, after);
            }
            else if (before.Own.Total > 0)
            {
                world.Remove<Shelves>(one);
            }
        }
        return Refusal.None;
    }
}
