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
/// The mind of each neighbor. It looks at the land, feels, and sends people, to the city of the player and to each other
/// one. It has no other power over them: everything that it does is a person with words or goods.
/// </summary>
public sealed class DiplomacySystem : ISystem
{
    private const int Interval = 200;
    private const int Day = Calendar.TicksPerDay;

    /// <summary>A messenger who starts later comes home at night.</summary>
    internal const int LastStart = 1_800;

    /// <summary>The people who carry one present.</summary>
    internal const int Helpers = 3;

    private const int Close = 60;
    private const int PromiseTime = 4 * Day;

    /// <summary>An agreement without a trip for this time ends.</summary>
    private const int Idle = 4 * Day;

    private readonly Territory _territory = new();

    public void Tick(World world)
    {
        foreach (var (entity, _) in world.All<City>())
        {
            if ((world.Now + (entity.Id * 13L)) % Interval != 0 || !Ownership.HasPeople(world, entity.Id))
            {
                continue;
            }
            Replies.Give(world, entity.Id);
            DropLostOffers(world, entity.Id);

            // The city of the player comes first, so its messengers never wait for the talk of the others.
            foreach (var other in Ownership.Cities(world))
            {
                if (other == Ownership.FirstCity || (other != entity.Id && Ownership.HasPeople(world, other)))
                {
                    Think(world, entity.Id, other);
                }
            }
        }
    }

    // An offer whose messenger never came home.
    private static void DropLostOffers(World world, int city)
    {
        foreach (var (entity, offer) in world.All<Agreement>())
        {
            if (!offer.IsAgreed && offer.Carrier == city && world.All<Journey>().All(item => item.Component.Subject != entity.Id))
            {
                world.Destroy(entity);
            }
        }
    }

    private void Think(World world, int city, int other)
    {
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
        var isOnTheWay = Ownership.All<Journey>(world, city).Any(item => item.Component.Choices.Count > 0);
        var relation = Relations.Of(world, city, other);
        if (!isOnTheWay && (relation.LastMessage < 0 || world.Now - relation.LastMessage >= Day / 2)
            && Messages.Choose(world, city, other, relation) is { } journey && Envoys.Send(world, city, journey))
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
        var agreements = world.All<Agreement>().Count(item => item.Component is { IsAgreed: true, Owed: 0 } && item.Component.IsBetween(city, other));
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
                News.Report(world, NoticeKind.TradeStopped, Severity.Info, Ownership.Middle(world, city), city, 1, other);
            }
            else
            {
                pause = party > 0 ? Pause.NobodyCanGo : pause;
                if (pause != agreement.Pause)
                {
                    world.Set(entity, agreement with { Pause = pause });
                    News.Report(world, NoticeKind.TradeWaits, Severity.Info, Ownership.Middle(world, city), city, 1, other);
                }
            }
        }
    }
}
