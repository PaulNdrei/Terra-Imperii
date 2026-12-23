using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Notices;

namespace Terra.Sim.Diplomacy;

/// <summary>What the answers of the player change in the mind of the neighbor, and in the world.</summary>
internal static class Outcomes
{
    /// <summary>After an answer, the city waits this long before it offers trade again.</summary>
    private const int OfferPause = 3 * Calendar.TicksPerDay;
    private const int MostMissed = 3;

    /// <summary>The host answers. The messenger knows it at once, and the own city hears it later.</summary>
    public static Refusal Answer(World world, int host, Entity messenger, Choice choice)
    {
        if (!world.TryGet<Journey>(messenger, out var journey) || journey.Host != host)
        {
            return Refusal.Gone;
        }
        if (journey.Stage != Stage.Wait || journey.Answer != Choice.None)
        {
            return Refusal.NotReady;
        }
        if (!journey.Choices.Contains(choice))
        {
            return Refusal.WrongPlace;
        }
        if (Journey.TakesGoods(choice) && JourneySteps.InStores(world, host, journey.Gets.Good) < journey.Gets.Amount)
        {
            return Refusal.NothingThere;
        }
        if (choice == Choice.TakeAway)
        {
            var building = new Entity(journey.Subject);
            _ = world.Has<Site>(building) ? Construction.Cancel(world, building) : Demolishing.Start(world, building, null);
        }
        world.Set(messenger, journey with { Answer = choice });
        return Refusal.None;
    }

    /// <summary>The goods are in the store of the host.</summary>
    public static void Delivered(World world, int from, Journey journey)
    {
        if (journey.Purpose != Purpose.BringGift)
        {
            return;
        }
        if (journey.Host == Ownership.FirstCity)
        {
            News.Report(world, NoticeKind.GiftCame, Severity.Info, Ownership.Middle(world, journey.Host), 0, journey.Gives.Amount);
        }
        else
        {
            var points = Math.Max(1, journey.Gives.Amount * Market.Value(journey.Gives.Good) / 3);
            Relations.Remember(world, journey.Host, from, RelationPart.Trust, RelationCause.Gift, points, 30);
        }
    }

    /// <summary>The messenger or the carrier is home and tells what happened.</summary>
    public static void Home(World world, int city, Entity person, Journey journey)
    {
        if (city == Ownership.FirstCity)
        {
            return; // The player already knows, and decides what to feel.
        }
        var host = journey.Host;
        void Trust(RelationCause cause, int points) => Relations.Remember(world, city, host, RelationPart.Trust, cause, points);

        if (journey.Purpose is not (Purpose.Trade or Purpose.BringGift) && journey.Answer == Choice.None)
        {
            Trust(RelationCause.IgnoredMessenger, -3);
        }
        switch (journey.Purpose, journey.Answer)
        {
            case (Purpose.Greet, Choice.Welcome):
                Trust(RelationCause.Welcome, 8);
                break;
            case (Purpose.Greet, Choice.SendAway):
                Trust(RelationCause.SentAway, -8);
                break;
            case (Purpose.Greet, Choice.GiveGift) when world.Get<Hands>(person).Amount > 0:
                Trust(RelationCause.Welcome, 8);
                Trust(RelationCause.Gift, 8);
                break;
            case (Purpose.AskForFood, Choice.GiveGift) when world.Get<Hands>(person).Amount > 0:
                Trust(RelationCause.Helped, 20);
                break;
            case (Purpose.AskForFood, Choice.Refuse):
                Trust(RelationCause.RefusedHelp, -6);
                break;
            case (Purpose.Complain or Purpose.Warn, _):
                Land(world, city, person, journey, Trust);
                break;
            case (Purpose.OfferTrade, _):
                Offer(world, city, journey);
                break;
            case (Purpose.OfferPeace, Choice.Accept):
                Relations.Change(world, city, host, relation => relation with { Stance = Stance.Open, Since = world.Now, NextOffer = 0 });
                break;
            case (Purpose.OfferPeace, Choice.Refuse):
                Trust(RelationCause.RefusedPeace, -5);
                break;
            case (Purpose.Trade, _):
                Exchange(world, city, journey, Trust);
                break;
        }
    }

    /// <summary>The city stops all trade. Its people come back only with words.</summary>
    public static void Close(World world, int city, int host)
    {
        foreach (var (entity, agreement) in world.All<Agreement>())
        {
            if (agreement.Carrier == city && agreement.Partner == host)
            {
                world.Destroy(entity);
            }
        }
        Relations.Change(world, city, host, relation => relation with { Stance = Stance.Closed, Since = world.Now });
        News.Report(world, NoticeKind.TradeStopped, Severity.Warning, Ownership.Middle(world, city), 0, 1, host);
    }

    private static void Land(World world, int city, Entity person, Journey journey, Action<RelationCause, int> trust)
    {
        var (entity, wrong) = Grievances.Of(world, city, journey.Host)
            .FirstOrDefault(item => item.Grievance.Cause == GrievanceCause.Building && item.Grievance.Place == journey.Subject);
        if (wrong == null)
        {
            return; // The building is already gone.
        }
        var isWarning = journey.Purpose == Purpose.Warn;
        var (talks, points) = journey.Answer switch
        {
            Choice.TakeAway => (Talks.Promised, wrong.Points),
            Choice.Pay when world.Get<Hands>(person).Amount > 0 => (Talks.Settled, Math.Max(1, wrong.Points / 4)),
            Choice.Apologize when wrong.Talks == Talks.None => (Talks.Apologized, wrong.Points * 2 / 3),
            _ => (isWarning ? Talks.Failed : Talks.Refused, wrong.Points),
        };
        world.Set(entity, wrong with { Talks = talks, Points = points, Since = world.Now });
        switch (journey.Answer)
        {
            case Choice.Pay when talks == Talks.Settled:
                trust(RelationCause.Paid, 6);
                break;
            case Choice.Apologize:
                trust(talks == Talks.Apologized ? RelationCause.Apology : RelationCause.EmptyApology, talks == Talks.Apologized ? 4 : -6);
                break;
            case Choice.Refuse:
                trust(RelationCause.RefusedToTalk, -8);
                Relations.Remember(world, city, journey.Host, RelationPart.Fear, RelationCause.Defiance, 4, 20);
                break;
        }
        if (talks == Talks.Failed && Relations.Of(world, city, journey.Host).Stance == Stance.Open)
        {
            Close(world, city, journey.Host);
        }
    }

    private static void Offer(World world, int city, Journey journey)
    {
        var entity = new Entity(journey.Subject);
        if (world.TryGet<Agreement>(entity, out var offer))
        {
            if (journey.Answer == Choice.Accept)
            {
                world.Set(entity, offer with { IsAgreed = true });
            }
            else
            {
                world.Destroy(entity);
            }
        }
        Relations.Change(world, city, journey.Host, relation => relation with { NextOffer = world.Now + OfferPause });
    }

    private static void Exchange(World world, int city, Journey journey, Action<RelationCause, int> trust)
    {
        var entity = new Entity(journey.Subject);
        if (!world.TryGet<Agreement>(entity, out var agreement))
        {
            return; // Somebody ended it while the carrier was on the way.
        }
        if (journey.Answer == Choice.Accept)
        {
            world.Set(entity, agreement with { Done = agreement.Done + 1, Missed = 0 });
            Relations.Remember(world, city, journey.Host, RelationPart.Trust, RelationCause.KeptAgreement, 2);
            Relations.Remember(world, city, journey.Host, RelationPart.Trade, RelationCause.Exchanges, 2);
            return;
        }
        trust(RelationCause.BrokenAgreement, -1);
        var missed = agreement.Missed + 1;
        if (missed < MostMissed * agreement.Carriers)
        {
            world.Set(entity, agreement with { Missed = missed });
            News.Report(world, NoticeKind.TradeMissed, Severity.Warning, Ownership.Middle(world, journey.Host), 0, 1, journey.Host);
            return;
        }
        world.Destroy(entity);
        trust(RelationCause.BrokenAgreement, -5);
        Relations.Change(world, city, journey.Host, relation => relation with { NextOffer = world.Now + OfferPause });
        News.Report(world, NoticeKind.TradeStopped, Severity.Warning, Ownership.Middle(world, city), 0, 1, journey.Host);
    }
}
