using Terra.Sim.Borders;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Terrain;

namespace Terra.Sim.Diplomacy;

/// <summary>How a computer city finds, keeps and forgets the wrongs on its land.</summary>
internal sealed class LandWatch
{
    private const int Day = Calendar.TicksPerDay;
    private const int PromiseTime = 4 * Day;

    private readonly Territory _territory = new();

    public void Look(World world, int city, int other, bool isNewDay)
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
}
