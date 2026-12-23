using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Cities;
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

    /// <summary>A number of the rules as this city has it.</summary>
    internal static int Of(World world, Entity thing, Gain gain, int number) =>
        number * Percent(world, Ownership.Of(world, thing), gain) / 100;

    /// <summary>The units of one batch in a workshop of this city. A better oven helps all that people bake.</summary>
    public static int Batch(World world, int city, Recipe recipe) =>
        recipe.Deed == Deed.Bake ? recipe.Amount * Percent(world, city, Gain.Bread) / 100 : recipe.Amount;

    /// <summary>
    /// The number that the player reads, with this many percent. For work, it is what a normal adult does in ten minutes.
    /// </summary>
    public static int Shown(Gain gain, int percent)
    {
        // The division comes last, so that the text and the rule agree.
        var (number, work) = gain switch
        {
            Gain.Sowing => (Calendar.TicksPerDay, ActionRules.SowTicks),
            Gain.Harvest => (Calendar.TicksPerDay, ActionRules.HarvestTicks),
            Gain.Chopping => (DayOfWork, Timber.Work(new(TreeKind.Broadleaf, 1000, 0))),
            Gain.Digging => (DayOfWork, BatchWork(BuildingType.Quarry)),
            Gain.Building => (DayOfWork, BuildingKinds.Of(BuildingType.Hut).Work),
            Gain.Grinding => (DayOfWork, BatchWork(BuildingType.Mill)),
            Gain.Water => (DayOfWork, BatchWork(BuildingType.Well)),
            Gain.Bread => (BuildingKinds.Of(BuildingType.Bakery).Recipe!.Amount, 1),
            Gain.Shelves => (BuildingKinds.Of(BuildingType.Store).ShelfLimit, 1),
            Gain.Barn => (BuildingKinds.Of(BuildingType.Farm).OutputLimit, 1),
            Gain.LongLife => (LifeSystem.OldAge, 1),
            Gain.Lessons => (DayOfWork * Schools.Seats, BatchWork(BuildingType.School)),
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

    private static int BatchWork(BuildingType type) => BuildingKinds.Of(type).Recipe!.Work;
}
