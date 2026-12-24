using Terra.Sim.Actions;
using Terra.Sim.Borders;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Notices;
using Terra.Sim.Terrain;
using Terra.Sim.Work;

namespace Terra.Sim.Diplomacy;

/// <summary>
/// The mind of each neighbor. It looks at the land, feels, and sends people. It has no other power over the first city:
/// everything that it does is a person with words or goods.
/// </summary>
public sealed class DiplomacySystem : ISystem
{
    private const int Interval = 200;

    /// <summary>
    /// The first messenger arrives between the fifth and the tenth minute: after the first hints, and before the player
    /// thinks that nobody lives there.
    /// </summary>
    private const int FirstVisit = 3_200;
    private const int TicksForEachCell = 11;
    private const int Day = Calendar.TicksPerDay;

    /// <summary>A messenger who starts later comes home at night.</summary>
    private const int LastStart = 1_800;

    private const int Close = 60;
    private const int PromiseTime = 4 * Day;
    private const int MostAgreements = 3;

    /// <summary>In hundredths of a day. After a bad harvest, a city asks before its people starve.</summary>
    private const int HungryCity = 220;
    private const int ColdCity = 150;
    private const int Helpers = 3;

    /// <summary>A hot city with such a bad opinion does not lose time with a complaint.</summary>
    private const int VeryHot = 75;
    private const int BadOpinion = -15;

    /// <summary>An agreement without a trip for this time ends.</summary>
    private const int Idle = 4 * Day;

    private readonly Territory _territory = new();

    public void Tick(World world)
    {
        foreach (var (entity, _) in world.All<City>())
        {
            if ((world.Now + (entity.Id * 13L)) % Interval == 0 && Ownership.All<Needs>(world, entity.Id).Count > 0)
            {
                Think(world, entity.Id, Ownership.FirstCity);
            }
        }
    }

    private void Think(World world, int city, int other)
    {
        // An offer whose messenger never came home.
        foreach (var (entity, offer) in world.All<Agreement>())
        {
            if (!offer.IsAgreed && offer.Carrier == city && world.All<Journey>().All(item => item.Component.Subject != entity.Id))
            {
                world.Destroy(entity);
            }
        }
        var isNewDay = Clock.TimeOfDay(world.Now) < Interval;
        LookAtTheLand(world, city, other, isNewDay);
        Feel(world, city, other, isNewDay);
        var isFirst = Relations.Of(world, city, other).LastMessage < 0;
        // Nobody travels in the snow, or far in the evening. The first messenger is in no hurry and takes the time.
        if (Clock.IsWinter(world.Now) || (Clock.TimeOfDay(world.Now) > LastStart && !isFirst))
        {
            foreach (var (entity, agreement) in world.All<Agreement>())
            {
                if (Clock.IsWinter(world.Now) && agreement is { IsAgreed: true, Pause: not Pause.Winter } && agreement.Carrier == city)
                {
                    world.Set(entity, agreement with { Pause = Pause.Winter });
                }
            }
            return;
        }
        SendCarriers(world, city, other);
        // Soldiers are the answer now, and nobody talks.
        if (Raids.Of(world, city, other) != null)
        {
            return;
        }
        var isOnTheWay = Ownership.All<Journey>(world, city).Any(item => item.Component.Choices.Count > 0);
        var relation = Relations.Of(world, city, other);
        if (!isOnTheWay && (relation.LastMessage < 0 || world.Now - relation.LastMessage >= Day / 2)
            && Message(world, city, other, relation) is { } journey && Envoys.Send(world, city, journey))
        {
            for (var i = 1; i < Helpers && journey.Purpose == Purpose.BringGift; i++)
            {
                Envoys.Send(world, city, journey);
            }
            Relations.Change(world, city, other, known => known with
            {
                LastMessage = world.Now,
                Topic = journey.Topic != Topic.None ? journey.Topic : known.Topic,
                NextPresent = journey.Purpose == Purpose.BringGift ? world.Now + (Calendar.TicksPerYear / 2) : known.NextPresent,
            });
        }
    }

    private void LookAtTheLand(World world, int city, int other, bool isNewDay)
    {
        // The old claims first: one of them can move to a new building, and then that building is no second wrong.
        foreach (var (entity, wrong) in Grievances.Of(world, city, other))
        {
            Update(world, entity, wrong, isNewDay);
        }
        var known = Grievances.Of(world, city, other).Select(item => item.Grievance.Place).ToHashSet();
        foreach (var (building, place) in Ownership.All<Building>(world, other))
        {
            if (_territory.Host(world, building) == city && !known.Contains(building.Id)
                && !known.Contains(Territory.Age(world, building)))
            {
                world.Set(world.Create(), new Grievance(
                    city, other, GrievanceCause.Building, Grievances.ZoneOf(world, city, place.Middle), building.Id, place.Middle,
                    Grievances.Weight(place.Type), Talks.None, world.Now));
            }
        }
    }

    private void Update(World world, Entity entity, Grievance wrong, bool isNewDay)
    {
        var building = new Entity(wrong.Place);
        if (wrong.Place != 0 && _territory.Host(world, building) == wrong.Victim)
        {
            var isReady = !world.Has<Site>(building);
            if (isReady && !wrong.IsBuilt)
            {
                world.Set(entity, wrong with { IsBuilt = true });
            }
            // A promise without work is not kept, and a new building in the same place is no answer.
            else if (wrong.Talks == Talks.Promised
                && (!world.TryGet<Demolition>(building, out var demolition) || demolition.Next != null || world.Now - wrong.Since > PromiseTime))
            {
                Relations.Remember(world, wrong.Victim, wrong.Offender, RelationPart.Trust, RelationCause.BrokenPromise, -20, 60);
                world.Set(entity, wrong with { Talks = Talks.Refused, Since = world.Now - (2 * Day) });
            }
            else if (isNewDay && wrong.Talks != Talks.Settled && wrong.Points < Grievances.Weight(world.Get<Building>(building).Type) + 20)
            {
                world.Set(entity, wrong with { Points = wrong.Points + 1 });
            }
            return;
        }
        if (wrong.Place != 0)
        {
            if (Successor(world, wrong) is { } next)
            {
                // One large building can stand in the place of two small ones.
                if (Grievances.Of(world, wrong.Victim, wrong.Offender).Any(item => item.Grievance.Place == next))
                {
                    world.Destroy(entity);
                    return;
                }
                world.Set(entity, wrong with { Place = next });
            }
            else if (wrong.IsBuilt)
            {
                Relations.Remember(world, wrong.Victim, wrong.Offender, RelationPart.Trust, RelationCause.LandReturned, 12);
                Relations.Reconcile(world, wrong.Victim, wrong.Offender);
                world.Set(entity, wrong with { Place = 0 });
                Forgive(world, entity);
            }
            else
            {
                world.Destroy(entity);
                Forgive(world, entity);
            }
        }
        else if (isNewDay)
        {
            var left = wrong.Points - Math.Max(1, wrong.Points / 8);
            if (left > 0)
            {
                world.Set(entity, wrong with { Points = left });
            }
            else
            {
                world.Destroy(entity);
            }
        }
    }

    // The payment was for the building. Nobody fetches the rest of it when the building is gone.
    private static void Forgive(World world, Entity wrong)
    {
        foreach (var (debt, agreement) in world.All<Agreement>())
        {
            if (agreement.Owed > 0 && agreement.Reason == wrong.Id)
            {
                world.Destroy(debt);
            }
        }
    }

    // The same wrong goes on in another building.
    private int? Successor(World world, Grievance wrong)
    {
        foreach (var (building, place) in Ownership.All<Building>(world, wrong.Offender))
        {
            if (place.Covers(Cell.Of(wrong.At)) && _territory.Host(world, building) == wrong.Victim)
            {
                return building.Id;
            }
        }
        return null;
    }

    private static void Feel(World world, int city, int other, bool isNewDay)
    {
        var (own, theirs) = (Ownership.All<Needs>(world, city).Count, Ownership.All<Needs>(world, other).Count);
        var middle = Cell.Of(Ownership.Middle(world, city));
        var near = Ownership.All<Building>(world, other).Count(item => !item.Component.Kind.Open
            && Math.Max(Math.Abs(item.Component.Column - middle.C), Math.Abs(item.Component.Row - middle.R)) < Close);
        var agreements = world.All<Agreement>().Count(item => item.Component is { IsAgreed: true, Owed: 0 } && item.Component.Carrier == city && item.Component.Partner == other);
        RelationReason[] facts =
        [
            new(RelationPart.Fear, RelationCause.Larger, 10 * Math.Clamp(((theirs * 100 / own) - 100) / 3, 0, 50)),
            new(RelationPart.Fear, RelationCause.BuildsClose, 10 * Math.Min(24, near * 3)),
            new(RelationPart.Trade, RelationCause.Agreements, 150 * agreements),
        ];
        var before = Relations.Of(world, city, other);
        var after = facts.Aggregate(isNewDay ? Relations.Fade(before) : before, Relations.With);
        if (after.Reasons.ToString() != before.Reasons.ToString())
        {
            Relations.Change(world, city, other, _ => after);
        }
    }

    private static void SendCarriers(World world, int city, int other)
    {
        foreach (var (entity, agreement) in world.All<Agreement>())
        {
            if (!agreement.IsAgreed || agreement.Carrier != city || agreement.Partner != other || agreement.Next > world.Now)
            {
                continue;
            }
            var (party, pause) = Market.Party(world, agreement);
            var sent = 0;
            while (sent < party
                && Envoys.Send(world, city, new(other, Purpose.Trade, entity.Id, Stage.Load, world.Now, agreement.Brings, agreement.Takes)))
            {
                sent++;
            }
            if (sent > 0)
            {
                world.Set(entity, agreement with { Next = world.Now + Day - LastStart, Carriers = sent, Pause = Pause.None });
            }
            // Hungry people need another trade now.
            else if (world.Now - agreement.Next > Idle || (Market.IsFood(agreement.Takes.Good) && Market.IsHungry(world, other)))
            {
                // They have nothing more to bring. It is nobody's fault.
                world.Destroy(entity);
                News.Report(world, NoticeKind.TradeStopped, Severity.Info, Ownership.Middle(world, city), 0, 1, other);
            }
            else
            {
                pause = party > 0 ? Pause.NobodyCanGo : pause;
                if (pause != agreement.Pause)
                {
                    world.Set(entity, agreement with { Pause = pause });
                    News.Report(world, NoticeKind.TradeWaits, Severity.Info, Ownership.Middle(world, city), 0, 1, other);
                }
            }
        }
    }

    // The most important word first. The land comes before food, and food before trade.
    private static Journey? Message(World world, int city, int other, Relation relation)
    {
        var character = Character.Of(world, city);
        Journey Say(Purpose purpose, int subject = 0, Load? gets = null, Load? gives = null) =>
            new(other, purpose, subject, gives == null ? Stage.Go : Stage.Load, world.Now, gives ?? Load.None, gets ?? Load.None,
                Tone: character.Tone(purpose), IsClosed: relation.Stance == Stance.Closed && purpose is Purpose.Warn or Purpose.WarnOfTrees or Purpose.ComplainOfViolence);

        var isFirst = relation.LastMessage < 0;
        if (isFirst && world.Now + (Apart(world, city, other) * TicksForEachCell) < FirstVisit + character.Shyness)
        {
            return null;
        }
        // Behind closed doors, there is not much to say. A greedy city comes back sooner, for the payment.
        var isSilent = relation.Stance == Stance.Closed && world.Now - relation.LastMessage < character.Silence;
        if (!isSilent && AboutLand(world, city, other, relation, character) is { } wrong)
        {
            var (price, loads) = Market.Price(world, city, other, wrong.Grievance);
            // The first word about a wrong is never a threat, also behind closed doors.
            var purpose = wrong.Grievance.Asked == 0 || !Raids.CanThreaten(world, city, other) ? wrong.Purpose
                : wrong.Grievance.Cause == GrievanceCause.Building ? Purpose.Threaten : Purpose.ThreatenForHarm;
            return Say(purpose, wrong.Subject, price) with { Loads = loads };
        }
        if (relation.Stance == Stance.Closed)
        {
            var isOver = Grievances.Of(world, city, other).All(item => !Grievances.IsOpen(world, item.Grievance));
            return isOver && world.Now - Math.Max(relation.Since, relation.LastMessage) >= character.Delay(Day) ? Say(Purpose.OfferPeace) : null;
        }
        // An open city starts with an offer.
        if (isFirst && (character.Manner != Trait.Open || Offer() is null))
        {
            return Say(Purpose.Greet, gets: Market.Present(world, other));
        }
        if (relation.Trust > -20 && relation.NextAsk <= world.Now && Help(world, city, other) is { } help)
        {
            return Say(help.Purpose, gets: help.Price.Load) with { Loads = help.Price.Loads };
        }
        // A trade feeds more people than a present, so a present comes only when no offer can.
        var offered = Offer();
        var isGrateful = relation.Reasons.Items.Any(reason => reason.Cause == RelationCause.Helped);
        if ((offered is null || relation.NextOffer > world.Now) && (relation.Trust >= Relation.Friend || isGrateful) && Market.IsHungry(world, other) && Pantry.FoodDays(world, 0, city) > 2 * HungryCity
            && world.Now - relation.LastMessage >= Day)
        {
            return Say(Purpose.BringGift, gives: new(Good.Bread, Market.Most(Good.Bread)));
        }
        var isWarm = relation.Trust >= Relation.Warm;
        if (isWarm && Clock.SeasonOf(world.Now) == Season.Autumn && world.Now - relation.LastMessage >= Day / 2 && relation.NextPresent <= world.Now
            && Market.Present(world, city, other, Helpers) is { } present)
        {
            return Say(Purpose.BringGift, gives: present);
        }
        if (offered is not { } offer)
        {
            // Something small, so that the neighbor is alive. Nobody walks each day to people who do not answer.
            var isQuiet = Grievances.Of(world, city, other).All(item => !Grievances.IsOpen(world, item.Grievance));
            return isQuiet && relation.Trust > character.LeastTrust && world.Now - relation.LastMessage >= (Day - LastStart) << Math.Min(relation.Ignored, 3)
                ? Say(Purpose.Visit, gets: Market.Present(world, other)) with { Topic = Topics.Choose(world, city, other, relation), Tone = Trait.None }
                : null;
        }
        var entity = world.Create();
        world.Set(entity, offer);
        return Say(Purpose.OfferTrade, entity.Id) with { Tone = isFirst ? Trait.Open : character.Desire };

        Agreement? Offer() =>
            relation.Trust > character.LeastTrust && (relation.NextOffer <= world.Now || Market.IsHungry(world, other))
            && world.All<Agreement>().Count(item => item.Component.Owed == 0 && item.Component.Carrier == city && item.Component.Partner == other) < MostAgreements
                ? Market.Offer(world, city, other, relation.Trust)
                : null;
    }

    private static (Purpose Purpose, (Load Load, int Loads) Price)? Help(World world, int city, int other) =>
        Pantry.FoodDays(world, 0, city) < HungryCity && world.Now > Day ? (Purpose.AskForFood, Market.Help(world, other, Good.Bread, Good.Grain))
        : Clock.SeasonOf(world.Now) == Season.Autumn && Pantry.FuelDays(world, city) < ColdCity
            ? (Purpose.AskForWood, Market.Help(world, other, Good.Wood))
        : null;

    private static int Apart(World world, int city, int other)
    {
        var (from, to) = (Cell.Of(Ownership.Middle(world, city)), Cell.Of(Ownership.Middle(world, other)));
        return Math.Max(Math.Abs(from.C - to.C), Math.Abs(from.R - to.R));
    }

    // A complaint comes first in most cases. A warning comes after bad answers. Trade and fear make the city patient, but
    // each visit and each empty excuse takes some of that patience away.
    private static (Purpose Purpose, int Subject, Grievance Grievance)? AboutLand(
        World world, int city, int other, Relation relation, Character character)
    {
        var worst = Grievances.Of(world, city, other)
            .Where(item => Grievances.IsOpen(world, item.Grievance) && item.Grievance.Talks != Talks.Promised)
            .OrderByDescending(item => item.Grievance.Points).ThenBy(item => item.Entity.Id).ToArray();
        var resolve = Grievances.Total(world, city, other) + (Math.Max(0, -relation.Trust) / 2) + (Math.Max(0, relation.Excuses - 2) * 15)
            - (Math.Max(0, relation.Trust) / 5) - (relation.Fear / 2) - (relation.Trade * (50 + character.Greed) / 200);
        foreach (var (entity, wrong) in worst)
        {
            var waited = world.Now - wrong.Since;
            bool IsTime(int days) => waited >= character.Delay(days * Day);
            var isResolute = resolve + (wrong.Asked * 6) >= character.Resolute;
            bool? warns = wrong.Talks switch
            {
                Talks.None => !IsTime(1) ? null : character.Heat >= VeryHot && relation.Trust <= BadOpinion,
                Talks.Apologized => IsTime(3) ? isResolute && wrong.Asked > 1 : null,
                Talks.Refused when isResolute => IsTime(2) ? true : null,
                Talks.Refused => IsTime(5) ? false : null,
                _ => IsTime(6) ? true : null,
            };
            if (warns is { } isWarning)
            {
                // The next blow closes the doors, so a warning would only repeat the complaint.
                if (wrong.Cause == GrievanceCause.Violence)
                {
                    return (Purpose.ComplainOfViolence, entity.Id, wrong);
                }
                return wrong.Cause == GrievanceCause.Trees
                    ? (isWarning ? Purpose.WarnOfTrees : Purpose.ComplainOfTrees, entity.Id, wrong)
                    : (isWarning ? Purpose.Warn : Purpose.Complain, entity.Id, wrong);
            }
        }
        return null;
    }
}
