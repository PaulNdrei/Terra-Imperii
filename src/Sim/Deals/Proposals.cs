using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Knowledge;

namespace Terra.Sim.Deals;

/// <summary>
/// What a neighbor proposes on its own. It comes in place of a visit, at most once in a year, so the player hears no more
/// messengers than without it.
/// </summary>
internal static class Proposals
{
    private const int Afraid = 40;
    private const int Kind = 10;

    /// <summary>The messenger with a deal, or null when the city wants nothing.</summary>
    public static Journey? Choose(World world, int city, int other, Relation relation)
    {
        return (Last(world, city, other).Component is { } last && world.Now - last.At < Calendar.TicksPerYear) || DealRules.Between(world, city, other).Count > 0
            || Wish(world, city, other, relation) is not { } wish || !IsPossible(world, city, other, wish.Gives, wish.Gets)
                ? null
                : DealTalks.Offer(world, city, other, wish.Gives, wish.Gets);
    }

    /// <summary>The messenger is on the way, so the next one waits for a year.</summary>
    public static void Remember(World world, int city, int other)
    {
        var last = Last(world, city, other);
        world.Set(last.Component is null ? world.Create() : last.Entity, new LastProposal(city, other, world.Now));
    }

    /// <summary>
    /// The last demand before a war. It comes only behind closed doors, when nobody paid for an attack, and the city is not
    /// afraid. It wants the goods that the messengers asked for before.
    /// </summary>
    public static Journey? LastDemand(World world, int city, int other, Relation relation, Grievance wrong)
    {
        if (wrong is not { Cause: GrievanceCause.Violence, Asked: >= 2 } || relation.Stance != Stance.Closed || relation.Fear >= Afraid
            || Wars.IsOn(world, city, other) || DealRules.Between(world, city, other).Count > 0)
        {
            return null;
        }
        var (load, loads) = Market.Price(world, city, other, wrong);
        return DealTalks.Offer(world, city, other, new([DealPart.Peace]), new([DealPart.Goods(load.Good, loads)]), true);
    }

    private static (Entity Entity, LastProposal Component) Last(World world, int city, int other) =>
        world.All<LastProposal>().FirstOrDefault(item => item.Component.From == city && item.Component.To == other);

    private static (DealParts Gives, DealParts Gets)? Wish(World world, int city, int other, Relation relation)
    {
        if (relation.Fear >= Afraid && relation.Trust < 0 && !DealRules.HavePeace(world, city, other))
        {
            // It pays for its sleep with what it has most of.
            var good = GoodKinds.Traded.Where(item => Market.Spare(world, city, item, 100) >= Market.Most(item))
                .OrderByDescending(item => Market.Share(world, city, item)).ThenBy(item => item).FirstOrDefault();
            return good == Good.None ? null : (new([DealPart.Tribute(good, 1)]), new([DealPart.Peace]));
        }
        if (relation.Trust < Kind)
        {
            return null;
        }
        if (DealRules.CanGive(world, city, other, DealPart.View) && relation.Trust >= Relation.Friend)
        {
            return (new([DealPart.View]), new([DealPart.View]));
        }
        var theirs = DealRules.Lessons(world, other, city).Order().Cast<Piece?>().FirstOrDefault();
        if (DealRules.Lessons(world, city, other).Order().Cast<Piece?>().FirstOrDefault() is { } ours)
        {
            // Two peoples learn from each other. Who has nothing to teach pays with goods.
            return Priced(world, city, other, DealPart.Teach(ours), theirs is { } lesson ? new([DealPart.Teach(lesson)]) : DealParts.None);
        }
        // Many people and no bed: a family looks for a home beside a friend.
        return new HomeList(world, city).FreeBeds == 0 && DealRules.CanGive(world, city, other, DealPart.Family)
            ? Priced(world, city, other, DealPart.Family, DealParts.None)
            : null;
    }

    // What the city would say yes to, when the other one asked.
    private static (DealParts Gives, DealParts Gets)? Priced(World world, int city, int other, DealPart gives, DealParts gets)
    {
        var verdict = DealJudge.Of(world, city, other, new([gives]), gets);
        return verdict.Why == Objection.None ? (new([gives]), gets)
            : verdict is { Why: Objection.TooLittle, Wants: { } wants } ? (new([gives]), wants)
            : null;
    }

    // The own part must be there, and the other city can say yes.
    private static bool IsPossible(World world, int city, int other, DealParts gives, DealParts gets) =>
        gives.Items.All(part => DealRules.CanGive(world, city, other, part)) && gets.Items.All(part => DealRules.CanGive(world, other, city, part));
}
