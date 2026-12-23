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
using Terra.Sim.Paths;
using Terra.Sim.Terrain;
using Terra.Sim.Work;

namespace Terra.Sim.Diplomacy;

/// <summary>
/// The mind of each neighbor. It looks at the land, feels, and sends people. It has no other power over the first city:
/// everything that it does is a person with words or goods.
/// </summary>
public sealed class DiplomacySystem(Ways ways) : ISystem
{
    private const int Interval = 200;
    private const int Day = Calendar.TicksPerDay;

    /// <summary>A messenger who starts later comes home at night.</summary>
    private const int LastStart = 1_800;

    /// <summary>A warning costs the city its trade, so it needs a good reason.</summary>
    private const int Resolute = 15;
    private const int Close = 60;
    private const int PromiseTime = 4 * Day;
    private const int MostAgreements = 2;
    private const int HungryCity = 150;
    private const int Friend = 30;

    /// <summary>An agreement without a trip for this time ends.</summary>
    private const int Idle = 4 * Day;

    private readonly Territory _territory = new();

    public void Tick(World world)
    {
        JourneySteps.LookAhead(world, ways);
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
        // Nobody travels in the snow, or far in the evening.
        if (Clock.IsWinter(world.Now) || Clock.TimeOfDay(world.Now) > LastStart)
        {
            return;
        }
        SendCarriers(world, city, other);
        var isOnTheWay = Ownership.All<Journey>(world, city).Any(item => item.Component.Choices.Count > 0);
        var relation = Relations.Of(world, city, other);
        if (!isOnTheWay && (relation.LastMessage < 0 || world.Now - relation.LastMessage >= Day / 2)
            && Message(world, city, other, relation) is { } journey && Envoys.Send(world, city, journey))
        {
            Relations.Change(world, city, other, known => known with { LastMessage = world.Now });
        }
    }

    private void LookAtTheLand(World world, int city, int other, bool isNewDay)
    {
        var known = Grievances.Of(world, city, other).Where(item => item.Grievance.Place != 0).ToDictionary(item => item.Grievance.Place, item => item.Entity);
        foreach (var (building, place) in Ownership.All<Building>(world, other))
        {
            if (_territory.Host(world, building) == city && !known.ContainsKey(building.Id))
            {
                world.Set(world.Create(), new Grievance(
                    city, other, GrievanceCause.Building, Grievances.ZoneOf(world, city, place.Middle), building.Id, place.Middle,
                    Grievances.Weight(place.Type), Talks.None, world.Now));
            }
        }
        foreach (var (entity, wrong) in Grievances.Of(world, city, other))
        {
            Update(world, entity, wrong, isNewDay);
        }
    }

    private void Update(World world, Entity entity, Grievance wrong, bool isNewDay)
    {
        var building = new Entity(wrong.Place);
        if (wrong.Place != 0 && _territory.Host(world, building) == wrong.Victim)
        {
            // A promise without work is not kept.
            if (wrong.Talks == Talks.Promised && (!world.Has<Demolition>(building) || world.Now - wrong.Since > PromiseTime))
            {
                Relations.Remember(world, wrong.Victim, wrong.Offender, RelationPart.Trust, RelationCause.BrokenPromise, -20, 60);
                world.Set(entity, wrong with { Talks = Talks.Refused, Since = world.Now - Day });
            }
            else if (isNewDay && wrong.Talks != Talks.Settled && wrong.Points < Grievances.Weight(world.Get<Building>(building).Type) + 20)
            {
                world.Set(entity, wrong with { Points = wrong.Points + 1 });
            }
            return;
        }
        if (wrong.Place != 0)
        {
            Relations.Remember(world, wrong.Victim, wrong.Offender, RelationPart.Trust, RelationCause.LandReturned, 6, 20);
            world.Set(entity, wrong with { Place = 0 });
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

    private static void Feel(World world, int city, int other, bool isNewDay)
    {
        var (own, theirs) = (Ownership.All<Needs>(world, city).Count, Ownership.All<Needs>(world, other).Count);
        var middle = Cell.Of(Ownership.Middle(world, city));
        var near = Ownership.All<Building>(world, other).Count(item => !item.Component.Kind.Open
            && Math.Max(Math.Abs(item.Component.Column - middle.C), Math.Abs(item.Component.Row - middle.R)) < Close);
        var agreements = world.All<Agreement>().Count(item => item.Component.IsAgreed && item.Component.Carrier == city && item.Component.Partner == other);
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
            var sent = 0;
            while (sent < agreement.Carriers && Market.CanSend(world, city, agreement.Brings)
                && Envoys.Send(world, city, new(other, Purpose.Trade, entity.Id, Stage.Load, world.Now, agreement.Brings, agreement.Takes)))
            {
                sent++;
            }
            if (sent > 0)
            {
                world.Set(entity, agreement with { Next = world.Now + Day - LastStart });
            }
            else if (world.Now - agreement.Next > Idle)
            {
                // They have nothing more to bring. It is nobody's fault.
                world.Destroy(entity);
                News.Report(world, NoticeKind.TradeStopped, Severity.Info, Ownership.Middle(world, city), 0, 1, other);
            }
        }
    }

    // The most important word first. The land comes before food, and food before trade.
    private static Journey? Message(World world, int city, int other, Relation relation)
    {
        Journey Say(Purpose purpose, int subject = 0, Load? gets = null, Load? gives = null) =>
            new(other, purpose, subject, gives == null ? Stage.Go : Stage.Load, world.Now, gives ?? Load.None, gets ?? Load.None);

        if (relation.LastMessage < 0)
        {
            return Say(Purpose.Greet, gets: Market.Present(world, other));
        }
        if (AboutLand(world, city, other, relation) is { } wrong)
        {
            return Say(wrong.Purpose, wrong.Place, Market.Price(world, city, other));
        }
        if (relation.Stance == Stance.Closed)
        {
            var isOver = Grievances.Of(world, city, other).All(item => item.Grievance.Place == 0 || item.Grievance.Talks == Talks.Settled);
            return isOver && world.Now - Math.Max(relation.Since, relation.LastMessage) >= Day ? Say(Purpose.OfferPeace) : null;
        }
        if (Pantry.FoodDays(world, 0, city) < HungryCity && relation.Trust > -20)
        {
            return world.Now - relation.LastMessage >= Day ? Say(Purpose.AskForFood, gets: Market.Meal(world, other)) : null;
        }
        if (relation.Trust >= Friend && Pantry.FoodDays(world, 0, other) < HungryCity && Pantry.FoodDays(world, 0, city) > 3 * HungryCity)
        {
            return Say(Purpose.BringGift, gives: new(Good.Bread, Market.Most(Good.Bread)));
        }
        var count = world.All<Agreement>().Count(item => item.Component.Carrier == city && item.Component.Partner == other);
        if (relation.Trust <= -10 || relation.NextOffer > world.Now || count >= MostAgreements
            || Market.Offer(world, city, other, relation.Trust) is not { } offer)
        {
            return null;
        }
        var entity = world.Create();
        world.Set(entity, offer);
        return Say(Purpose.OfferTrade, entity.Id);
    }

    // A complaint comes first. A warning comes after bad answers, and only when it is worth the price.
    private static (Purpose Purpose, int Place)? AboutLand(World world, int city, int other, Relation relation)
    {
        var worst = Grievances.Of(world, city, other).Select(item => item.Grievance)
            .Where(item => item.Place != 0 && item.Talks is not (Talks.Promised or Talks.Settled))
            .OrderByDescending(item => item.Points).ThenBy(item => item.Place).ToArray();
        var resolve = Grievances.Total(world, city, other) + (Math.Max(0, -relation.Trust) / 2) - (relation.Fear / 2) - (relation.Trade / 2);
        foreach (var wrong in worst)
        {
            var waited = world.Now - wrong.Since;
            Purpose? next = wrong.Talks switch
            {
                Talks.None => Purpose.Complain,
                Talks.Apologized => waited >= 2 * Day ? Purpose.Complain : null,
                Talks.Refused when resolve >= Resolute => waited >= Day ? Purpose.Warn : null,
                Talks.Refused => waited >= 6 * Day ? Purpose.Complain : null,
                _ => waited >= 5 * Day ? Purpose.Warn : null,
            };
            if (next is { } purpose)
            {
                return (purpose, wrong.Place);
            }
        }
        return null;
    }
}

/// <summary>Finds the person who goes.</summary>
internal static class Envoys
{
    /// <summary>A healthy, rested adult with free hands goes. It is false when nobody can go now.</summary>
    public static bool Send(World world, int city, Journey journey)
    {
        // A hungry city has only hungry messengers.
        var food = journey.Purpose == Purpose.AskForFood ? 250 : 500;
        (Entity Person, bool HasJob)? best = null;
        foreach (var (person, needs) in Ownership.All<Needs>(world, city))
        {
            var citizen = world.Get<Citizen>(person);
            if (needs.Food < food || needs is not { Water: >= 500, Sleep: >= 400, Health: >= 700 } || !Body.IsAdult(citizen, world.Now)
                || Body.MostWeight(citizen, world.Now) < 40 || world.Get<Hands>(person) != Hands.Empty || world.Has<Journey>(person)
                || world.Has<Families.Leaving>(person) || world.Has<Controlled>(person))
            {
                continue;
            }
            var hasJob = world.Has<Job>(person);
            if (best is null || (best.Value.HasJob && !hasJob))
            {
                best = (person, hasJob);
            }
        }
        if (best is not { } chosen)
        {
            return false;
        }
        world.Remove<Errand>(chosen.Person);
        world.Remove<Doing>(chosen.Person);
        world.Remove<Stay>(chosen.Person);
        world.Set(chosen.Person, journey);
        return true;
    }
}
