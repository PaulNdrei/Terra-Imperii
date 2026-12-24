using Terra.Sim.Borders;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Deposits;
using Terra.Sim.Goods;
using Terra.Sim.Sight;

namespace Terra.Sim.Diplomacy;

/// <summary>
/// Two cities want the stone of the same zone. The neighbor speaks about it before it feels a wrong: it asks for the
/// right to dig, or for a part of the stone.
/// </summary>
internal static class DigTalks
{
    /// <summary>The next question comes two years later.</summary>
    private const int Pause = 2 * Calendar.TicksPerYear;
    private const int LeastTrust = -20;

    /// <summary>What the neighbor wants to ask now, or null. The subject is the zone, or the building of the other city.</summary>
    public static (Purpose Purpose, int Subject)? Choose(World world, int city, int other, Relation relation, KnownBorders borders)
    {
        const Good good = Good.Stone;
        if (relation.Trust <= LeastTrust || relation.NextDig > world.Now)
        {
            return null;
        }
        if (Newcomer(world, city, other, good) is { } building)
        {
            return (Purpose.AskToShare, building.Id);
        }
        if (DigRights.HasPlace(world, city, good))
        {
            return null;
        }
        var zones = DigRights.Around(world, city, good, borders.For(world, city));
        return zones.Any(zone => zone.IsOpen) ? null
            : zones.Where(zone => zone.Rival == other).OrderBy(zone => Digging.Apart(zone.Deposit.Heart, Ownership.Middle(world, city)))
                .Select(zone => ((Purpose, int)?)(Purpose.AskToDig, zone.Entity.Id)).FirstOrDefault();
    }

    /// <summary>The own city hears the answer.</summary>
    public static void Home(World world, int city, Journey journey, bool hasGoods, Action<RelationCause, int> trust)
    {
        Relations.Change(world, city, journey.Host, relation => relation with { NextDig = world.Now + Pause });
        switch (journey.Answer)
        {
            case Choice.Accept when world.TryGet<Deposit>(new(journey.Subject), out var deposit):
                DigRights.Grant(world, city, deposit.Zone);
                trust(RelationCause.Helped, 14);
                break;
            case Choice.GiveGift when hasGoods:
                trust(RelationCause.Helped, 10);
                break;
            case Choice.TakeAway:
                trust(RelationCause.LandReturned, 12);
                break;
            case Choice.Refuse:
                trust(RelationCause.RefusedHelp, -8);
                break;
        }
    }

    // A building of the other city that came later into a zone where the city digs. With much stone left, there is enough
    // for both.
    private static KnownBuilding? Newcomer(World world, int city, int other, Good good)
    {
        if (Digging.IsEndless(world))
        {
            return null;
        }
        foreach (var (own, place) in Ownership.All<Building>(world, city))
        {
            if (place.Kind.Digs != good || Digging.Under(world, place) is not (_, var deposit) || deposit.Left * 2L > deposit.Whole || deposit.Left == 0)
            {
                continue;
            }
            if (Outlook.Buildings(world, city, other).FirstOrDefault(theirs => theirs.Building.Kind.Digs == good && theirs.First > Territory.Age(world, own)
                    && Outlook.IsLeaving(world, city, theirs) != true && Digging.Under(world, theirs.Building)?.Deposit.Zone == deposit.Zone) is { } newcomer)
            {
                return newcomer;
            }
        }
        return null;
    }
}
