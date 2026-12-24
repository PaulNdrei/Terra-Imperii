using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Knowledge;
using Terra.Sim.Living;

namespace Terra.Sim.Deals;

/// <summary>What a neighbor thinks of a deal.</summary>
/// <param name="Why">Why it says no, or None.</param>
/// <param name="Wants">What it would want to get in place of the offer, or null when no other price helps.</param>
public sealed record Verdict(Objection Why, DealParts? Wants = null);

/// <summary>
/// How a neighbor counts. Each part has a value in points, as the grievances: a full load of goods pays for about 8 of them.
/// It says yes when it gets at least so much as it gives.
/// </summary>
public static class DealJudge
{
    /// <summary>In tenths of a point.</summary>
    private const int LoadPrice = 80;
    private const int FullLoad = 12;
    private const int BadWinter = 300;
    private const int SmallCity = 14;

    /// <param name="world">The world.</param>
    /// <param name="judge">The neighbor.</param>
    /// <param name="other">The city that asks.</param>
    /// <param name="gives">What the neighbor would give.</param>
    /// <param name="gets">What it would get.</param>
    /// <param name="isUltimatum">A bad answer ends in a war.</param>
    /// <param name="isAtHome">No messenger is here to say what the other city has, so the neighbor counts with its own news.</param>
    public static Verdict Of(World world, int judge, int other, DealParts gives, DealParts gets, bool isUltimatum = false, bool isAtHome = false)
    {
        foreach (var part in gets.Items)
        {
            if (Problem(world, judge, other, part) is not Objection.None and var why)
            {
                return new(why);
            }
        }
        foreach (var part in gives.Items)
        {
            if (Doubt(world, judge, other, part, isUltimatum) is not Objection.None and var why)
            {
                return new(why);
            }
        }
        var relation = Relations.Of(world, judge, other);
        // The own offer has the right price already.
        if (gives.Find(DealKind.Trade) is { } daily && DealRules.FairTrade(world, judge, other) is { } fair && fair.Brings == daily.Load && gets.Find(DealKind.Trade)?.Load == fair.Takes)
        {
            (gives, gets) = (new(gives.Items.Where(part => part != daily)), new(gets.Items.Where(part => part.Kind != DealKind.Trade)));
            if (gives.Items.Count == 0)
            {
                return new(Objection.None);
            }
        }
        // A friend pays less, and somebody who broke a word pays more. In a danger, peace is worth more than goods.
        var cost = gives.Items.Sum(part => Cost(world, judge, other, part, gets)) * (100 - (Math.Clamp(relation.Trust, -60, 40) / 2)) / 100;
        var missing = cost - gets.Items.Sum(part => Worth(world, judge, other, part)) - (isUltimatum ? relation.Fear * 10 : 0);
        return missing <= 0 && (isUltimatum || gets.Items.Count > 0) ? new(Objection.None)
            : new(Objection.TooLittle, Price(world, judge, other, gets, Math.Max(1, missing), isAtHome));
    }

    /// <summary>The other city can give this, as far as the neighbor knows.</summary>
    internal static bool Seems(World world, int judge, int other, DealPart part, bool isAtHome) => isAtHome && part.Kind is (DealKind.Goods or DealKind.Tribute)
        ? Outlook.Stores(world, judge, other) is { } news && news.Held[part.Load.Good] >= part.Load.Amount * part.Loads
        : DealRules.CanGive(world, other, judge, part);

    /// <summary>The same offer with so many goods more that the city agrees, or null when the other city has not enough.</summary>
    private static DealParts? Price(World world, int judge, int other, DealParts gets, int missing, bool isAtHome)
    {
        foreach (var good in GoodKinds.Traded.OrderBy(good => Market.Share(world, judge, good)).ThenBy(good => good))
        {
            var before = gets.Items.FirstOrDefault(part => part.Kind == DealKind.Goods && part.Load.Good == good);
            var one = Load(world, judge, DealPart.Goods(good, 1).Load);
            var next = DealPart.Goods(good, (before?.Loads ?? 0) + ((missing + one - 1) / one));
            if (next.Loads <= DealPart.MostLoads && Seems(world, judge, other, next, isAtHome) && (before != null || gets.Items.Count < DealParts.Most))
            {
                return new(gets.Items.Where(part => part != before).Append(next));
            }
        }
        return null;
    }

    // Something is wrong with what the city would get.
    private static Objection Problem(World world, int judge, int other, DealPart part) => part.Kind switch
    {
        DealKind.People when new HomeList(world, judge).LargestRoom < 2 || Pantry.FoodDays(world, 4, judge) < BadWinter => Objection.NoHome,
        DealKind.Knowledge when KnowledgeRules.Of(world, judge) is not { } known || known.Knows(part.Piece) || !Books.Helps(Culture.Of(world, judge), part.Piece) => Objection.Useless,
        DealKind.Trade or DealKind.Peace => Objection.None,
        _ => DealRules.CanGive(world, other, judge, part) ? Objection.None : Objection.YouCannot,
    };

    // The city cannot give it, or does not want to.
    private static Objection Doubt(World world, int judge, int other, DealPart part, bool isUltimatum)
    {
        var trust = Relations.Of(world, judge, other).Trust;
        var (can, least) = part.Kind switch
        {
            // Not from what the own people need.
            DealKind.Goods or DealKind.Tribute => (Market.Spare(world, judge, part.Load.Good, 100) >= part.Load.Amount * part.Loads, -100),
            DealKind.Trade => (Market.Spare(world, judge, part.Load.Good, 100) >= part.Load.Amount, Character.Of(world, judge).LeastTrust),
            DealKind.People => (Ownership.All<Needs>(world, judge).Count >= SmallCity && DealRules.CanGive(world, judge, other, part), 10),
            DealKind.Knowledge => (DealRules.CanGive(world, judge, other, part), 0),
            DealKind.View => (DealRules.CanGive(world, judge, other, part), 10),
            _ => (DealRules.CanGive(world, judge, other, part), -100),
        };
        return !can ? Objection.WeCannot : trust < least && !isUltimatum ? Objection.Distrust : Objection.None;
    }

    // In tenths of a point.
    private static int Worth(World world, int judge, int other, DealPart part) => part.Kind switch
    {
        DealKind.Goods => Load(world, judge, part.Load) * part.Loads,
        DealKind.Tribute => Load(world, judge, part.Load) * part.Loads * DealKinds.Payments,
        DealKind.Trade => Load(world, judge, part.Load),
        // A calm neighbor is worth something, and more to a city that is afraid.
        DealKind.Peace => 20 + (Relations.Of(world, judge, other).Fear * 4) + (Wars.IsOn(world, judge, other) ? 300 : 0),
        DealKind.Land => LandPoints(world, judge, other, part.Place) * 10,
        DealKind.Knowledge => 60 + (Books.Row(Culture.Of(world, judge), part.Piece).Lessons * 10),
        DealKind.People => 200,
        _ => 60,
    };

    private static int Cost(World world, int judge, int other, DealPart part, DealParts gets) => part.Kind switch
    {
        DealKind.Goods => Load(world, judge, part.Load) * part.Loads,
        DealKind.Tribute => Load(world, judge, part.Load) * part.Loads * DealKinds.Payments,
        DealKind.Trade => Load(world, judge, part.Load),
        // The old wrongs are the price of peace. Land that comes back pays for its own wrong.
        DealKind.Peace => 10 * Grievances.Of(world, judge, other)
            .Where(item => Grievances.IsOpen(world, item.Grievance) && !gets.Items.Any(back => back.Kind == DealKind.Land && back.Place == item.Grievance.Place && item.Grievance.Place != 0))
            .Sum(item => item.Grievance.Points),
        DealKind.Land => 100 + (LandPoints(world, judge, other, part.Place) * 20),
        DealKind.Knowledge => 60 + (Books.Row(Culture.Of(world, other), part.Piece).Lessons * 10),
        DealKind.People => 300,
        _ => 60,
    };

    private static int LandPoints(World world, int judge, int other, int building) =>
        Grievances.Of(world, judge, other).Where(item => item.Grievance.Place == building).Select(item => item.Grievance.Points / 2).FirstOrDefault()
        + (world.TryGet<Building>(new(building), out var place) ? Grievances.Weight(place.Type) / 2 : 0);

    // A city that lacks a good counts it higher, and a greedy one wants more of it.
    private static int Load(World world, int judge, Load load)
    {
        var share = Market.Share(world, judge, load.Good);
        var need = share < 60 ? 150 : share > 200 ? 70 : 100;
        return Math.Max(1, load.Amount * Market.Value(load.Good) * LoadPrice * need / (FullLoad * (50 + Character.Of(world, judge).Greed)));
    }
}
