using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Notices;
using Terra.Sim.Sight;

namespace Terra.Sim.Deals;

/// <summary>A messenger brings a deal to the other city, and the answer home.</summary>
public static class DealTalks
{
    /// <summary>What the neighbor said last, when our messenger is home again, or null.</summary>
    public static DealReply? LastReply(World world, int city, int listener) =>
        FindReply(world, city, listener) is { Reply.At: >= 0 } known ? known.Reply : null;

    /// <summary>The deal that a messenger carries now, or null.</summary>
    public static Deal? Open(World world, int a, int b) =>
        DealRules.Between(world, a, b).Where(item => item.Deal.State == DealState.Offered).Select(item => item.Deal).FirstOrDefault();

    /// <summary>Our side of a deal: why we cannot promise it, or None.</summary>
    public static Refusal Check(World world, int city, int other, DealParts gives)
    {
        foreach (var part in gives.Items)
        {
            if (!DealRules.CanGive(world, city, other, part, gives))
            {
                return part.Kind is DealKind.Goods or DealKind.Tribute ? Refusal.NothingThere : Refusal.WrongPlace;
            }
        }
        return Refusal.None;
    }

    /// <summary>One of our people walks to the other city with the deal.</summary>
    internal static Refusal Propose(World world, int city, int other, DealParts gives, DealParts gets, bool isUltimatum)
    {
        if (city == other || !Ownership.Cities(world).Contains(other) || !Ownership.HasPeople(world, other))
        {
            return Refusal.Gone;
        }
        if (!Sights.Knows(world, city, other))
        {
            return Refusal.NotMet;
        }
        if (Open(world, city, other) != null)
        {
            return Refusal.MessengerOnTheWay;
        }
        // Nobody threatens a city that has the own word. Who wants to do it breaks the peace first, and pays for that.
        if (isUltimatum && DealRules.HavePeace(world, city, other))
        {
            return Refusal.PeaceGoesOn;
        }
        if (DealRules.Between(world, city, other).Count(item => item.Deal.State == DealState.Agreed) >= DealRules.Most)
        {
            return Refusal.EnoughDeals;
        }
        var refusal = Check(world, city, other, gives);
        if (refusal != Refusal.None)
        {
            return refusal;
        }
        if (Offer(world, city, other, gives, gets, isUltimatum) is not { } journey)
        {
            return Refusal.WrongPlace;
        }
        if (Envoys.Send(world, city, journey))
        {
            return Refusal.None;
        }
        world.Destroy(new(journey.Subject));
        return Refusal.NobodyCanGo;
    }

    /// <summary>The words of a messenger with this deal. The deal is in the world, and goes away when nobody carries it.</summary>
    internal static Journey? Offer(World world, int city, int other, DealParts gives, DealParts gets, bool isUltimatum = false)
    {
        if (!DealRules.IsWhole(gives, gets))
        {
            return null;
        }
        var deal = world.Create();
        world.Set(deal, new Deal(city, other, gives, gets, DealState.Offered, world.Now, isUltimatum ? Promises.Deadline(world.Now) : 0));
        return new(other, Purpose.Propose, deal.Id, Stage.Go, world.Now, Load.None, Load.None, IsClosed: isUltimatum);
    }

    /// <summary>A neighbor hears the messenger of another city, and answers with its own goals.</summary>
    internal static void Hear(World world, Entity messenger, Journey journey)
    {
        if (!world.TryGet<Deal>(new(journey.Subject), out var deal))
        {
            return;
        }
        var verdict = DealJudge.Of(world, deal.To, deal.From, deal.Gets, deal.Gives, deal.IsUltimatum);
        var known = FindReply(world, deal.To, deal.From);
        world.Set(known?.Entity ?? world.Create(), new DealReply(deal.To, deal.From, verdict.Why, verdict.Wants ?? DealParts.None, deal.Gets, -1, verdict.About is { } part ? new([part]) : DealParts.None));
        world.Set(messenger, journey with { Answer = verdict.Why == Objection.None ? Choice.Accept : Choice.Refuse });
    }

    /// <summary>The messenger is home. Now both cities know the answer.</summary>
    internal static void Home(World world, Journey journey)
    {
        var entity = new Entity(journey.Subject);
        if (!world.TryGet<Deal>(entity, out var deal) || deal.State != DealState.Offered)
        {
            return;
        }
        if (FindReply(world, deal.To, deal.From) is { } known)
        {
            world.Set(known.Entity, known.Reply with { At = world.Now });
        }
        // On the way home, a house or the goods can go away. Then there is nothing to begin, and nobody broke a word.
        var isPossible = DealRules.IsPossible(world, deal);
        if (journey.Answer == Choice.Accept && isPossible)
        {
            DealRules.Agree(world, entity, deal);
            return;
        }
        if (journey.Answer == Choice.Accept && !deal.IsUltimatum)
        {
            DealRules.Lapse(world, entity, deal);
            return;
        }
        // The doors of a neighbor can be open again before its messenger is home. Then the threat has no reason.
        var isOld = deal.From != Ownership.FirstCity && Relations.Of(world, deal.From, deal.To).Stance == Stance.Open;
        if (deal.IsUltimatum && !isOld)
        {
            world.Set(entity, deal with { State = DealState.Refused, Since = world.Now });
            News.Report(world, NoticeKind.WarNear, Severity.Danger, DealRules.MiddleOfNeighbor(world, deal), 0, 1, DealRules.Reader(deal));
            return;
        }
        world.Destroy(entity);
        if (deal.From == Ownership.FirstCity)
        {
            News.Report(world, NoticeKind.DealRefused, Severity.Info, DealRules.MiddleOfNeighbor(world, deal));
        }
    }

    /// <summary>Nobody met the last demand in time. This is the only way in which a deal ends in a war.</summary>
    internal static void Strike(World world, Entity entity, Deal deal)
    {
        world.Destroy(entity);
        DealRules.DropAll(world, deal.From, deal.To);
        Wars.Begin(world, deal.From, deal.To);
        foreach (var (city, other) in ((int, int)[])[(deal.From, deal.To), (deal.To, deal.From)])
        {
            if (city != Ownership.FirstCity && Relations.Of(world, city, other).Stance == Stance.Open)
            {
                Outcomes.Close(world, city, other);
            }
        }
        News.Report(world, NoticeKind.WarBegan, Severity.Danger, DealRules.MiddleOfNeighbor(world, deal), 0, 1, DealRules.Reader(deal));
    }

    private static (Entity Entity, DealReply Reply)? FindReply(World world, int city, int listener)
    {
        foreach (var item in world.All<DealReply>())
        {
            if (item.Component.City == city && item.Component.Listener == listener)
            {
                return item;
            }
        }
        return null;
    }
}
