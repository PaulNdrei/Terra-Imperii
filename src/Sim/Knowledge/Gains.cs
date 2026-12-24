using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Goods;
using Terra.Sim.Terrain;

namespace Terra.Sim.Knowledge;

/// <summary>What the knowledge makes better. Each gain is a number that the player can read, before and after.</summary>
public static class Gains
{
    /// <summary>The work of a normal adult in ten minutes: a day of the calendar.</summary>
    private const int DayOfWork = 100 * Calendar.TicksPerDay;

    /// <summary>The number of this city in percent of the first one.</summary>
    public static int Percent(World world, int city, Gain gain)
    {
        if (gain == Gain.None || KnowledgeRules.Of(world, city) is not { } known)
        {
            return 100;
        }
        var all = 100;
        foreach (var item in known.Pieces.Items)
        {
            if (item.IsKnown && PieceKinds.Of(item.Piece) is var kind && kind.Gain == gain)
            {
                all += kind.Percent;
            }
        }
        return all;
    }

    /// <summary>These people do the work that the gain makes better.</summary>
    internal static bool IsFor(Gain gain, Civilization people) => PeopleKinds.Of(people) is var kind && gain switch
    {
        Gain.None => false,
        Gain.Grinding => kind.Maker(Good.Flour) is not null,
        Gain.Bread => kind.Maker(Good.Bread) is not null,
        Gain.Lessons => kind.Builds(BuildingType.School),
        _ => true,
    };

    /// <summary>A number of the rules as this city has it.</summary>
    internal static int Of(World world, Entity thing, Gain gain, int number) =>
        number * Percent(world, Ownership.Of(world, thing), gain) / 100;

    /// <summary>The units of one batch in a workshop of this city. A better oven helps all that people bake.</summary>
    public static int Batch(World world, int city, Recipe recipe) =>
        recipe.Deed == Deed.Bake ? recipe.Amount * Percent(world, city, Gain.Bread) / 100 : recipe.Amount;

    /// <summary>
    /// The number that the player reads, with this many percent, for a city of these people. For work, it is what a normal adult does in ten minutes.
    /// </summary>
    public static int Shown(Gain gain, int percent, Civilization people)
    {
        BuildingKind Kind(BuildingType type) => BuildingKinds.Of(type, people);

        // Another people can make the good in another place. When nobody makes it, the shared row is the measure.
        Recipe Making(Good good, BuildingType shared) =>
            (PeopleKinds.Of(people).Maker(good) is { } maker ? Kind(maker).Recipe : null) ?? BuildingKinds.Shared(shared).Recipe!;
        // The division comes last, so that the text and the rule agree.
        var (number, work) = gain switch
        {
            Gain.Sowing => (Calendar.TicksPerDay, ActionRules.SowTicks),
            Gain.Harvest => (Calendar.TicksPerDay, ActionRules.HarvestTicks),
            Gain.Chopping => (DayOfWork, Timber.Work(new(TreeKind.Broadleaf, 1000, 0))),
            Gain.Digging => (DayOfWork, Making(Good.Stone, BuildingType.Quarry).Work),
            Gain.Building => (DayOfWork, Kind(BuildingType.Hut).Work),
            Gain.Grinding => (DayOfWork, Making(Good.Flour, BuildingType.Mill).Work),
            Gain.Water => (DayOfWork, Making(Good.Water, BuildingType.Well).Work),
            Gain.Bread => (Making(Good.Bread, BuildingType.Bakery).Amount, 1),
            Gain.Shelves => (Kind(BuildingType.Store).ShelfLimit, 1),
            Gain.Barn => (Kind(BuildingType.Farm).OutputLimit, 1),
            Gain.LongLife => (LifeSystem.OldAge, 1),
            Gain.Lessons => (DayOfWork * Schools.Seats, Kind(BuildingType.School).Recipe!.Work),
            _ => (0, 1),
        };
        return (int)((long)number * percent / (100L * work));
    }

    internal static Gain OfWork(Deed deed) => deed switch
    {
        Deed.Sow => Gain.Sowing,
        Deed.Harvest => Gain.Harvest,
        Deed.Chop => Gain.Chopping,
        Deed.Dig => Gain.Digging,
        Deed.Build => Gain.Building,
        Deed.Grind => Gain.Grinding,
        Deed.DrawWater => Gain.Water,
        Deed.Teach => Gain.Lessons,
        _ => Gain.None,
    };
}
