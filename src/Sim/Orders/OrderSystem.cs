using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Farming;
using Terra.Sim.Goods;
using Terra.Sim.Terrain;
using Terra.Sim.Work;

namespace Terra.Sim.Orders;

/// <summary>Does each order at its tick, in the order in which they came.</summary>
public sealed class OrderSystem : ISystem
{
    private const int RefusalStays = 5 * World.TicksPerSecond;

    /// <summary>
    /// Adds an order for a later tick, or for the next one. In a LAN game, each computer must add the same orders in
    /// the same sequence.
    /// </summary>
    public static void Give(World world, Order order, int delay = 0) =>
        world.Set(world.Create(), new PendingOrder(world.Now + delay, order));

    public void Tick(World world)
    {
        foreach (var (entity, refused) in world.All<RefusedOrder>())
        {
            if (refused.Tick + RefusalStays <= world.Now)
            {
                world.Destroy(entity);
            }
        }
        foreach (var (entity, pending) in world.All<PendingOrder>())
        {
            if (pending.Tick > world.Now)
            {
                continue;
            }
            world.Destroy(entity);
            var form = OrderCheck.Form(pending.Order);
            var refusal = form != Refusal.None ? form
                : IsForLeaver(world, pending.Order) ? Refusal.LeavesTheCity
                : Do(world, pending.Order);
            if (refusal != Refusal.None)
            {
                world.Set(entity, new RefusedOrder(world.Now, pending.Order, refusal));
            }
        }
    }

    // The body goes away at the edge of the map, also from the hands of a player.
    private static bool IsForLeaver(World world, Order order) => order switch
    {
        AssignJob assign => world.Has<Leaving>(new(assign.Person)),
        Send send => world.Has<Leaving>(new(send.Person)),
        Perform perform => world.Has<Leaving>(new(perform.Person)),
        TakeControl take => world.Has<Leaving>(new(take.Person)),
        _ => false,
    };

    private static Refusal Do(World world, Order order) => order switch
    {
        PlaceBuilding place => Place(world, place),
        PlaceFarm farm => Farm(world, farm),
        PlaceRoad road => Road(world, road),
        CancelSite cancel => Construction.Cancel(world, new(cancel.Site)),
        Demolish demolish => Demolishing.Start(world, new(demolish.Building), null),
        Replace replace => Exchange(world, new(replace.Building), replace.Type),
        AssignJob assign => Assign(world, new(assign.Person), new(assign.Workplace)),
        LeaveJob leave => Leave(world, new(leave.Person)),
        Send send => SendTo(world, new(send.Person), send.Errand),
        Perform perform => Act(world, new(perform.Person), perform.Act),
        TakeControl take => Control(world, new(take.Person)),
        ReleaseControl release => Release(world, new(release.Person)),
        _ => throw new NotSupportedException(order.ToString()),
    };

    private static Refusal Place(World world, PlaceBuilding order)
    {
        if (order.Type is BuildingType.Farm or BuildingType.Road)
        {
            return Refusal.WrongPlace;
        }
        var building = new Building(order.Type, order.Column, order.Row, order.Turn);
        var refusal = Placement.Check(world, building);
        if (refusal == Refusal.None)
        {
            Construction.Found(world, building, false);
        }
        return refusal;
    }

    private static Refusal Farm(World world, PlaceFarm order)
    {
        var building = new Building(BuildingType.Farm, order.Column, order.Row, order.Turn);
        var refusal = Farms.Check(world, building, order.Field);
        if (refusal == Refusal.None)
        {
            Farms.AddField(world, Construction.Found(world, building, false), order.Field);
        }
        return refusal;
    }

    private static Refusal Road(World world, PlaceRoad order)
    {
        var last = Refusal.None;
        var placed = false;
        foreach (var cell in order.Cells)
        {
            var road = new Building(BuildingType.Road, cell.C, cell.R, 0);
            var refusal = Placement.Check(world, road);
            if (refusal == Refusal.None)
            {
                Construction.Found(world, road, false);
                placed = true;
            }
            last = refusal == Refusal.None ? last : refusal;
        }
        return placed ? Refusal.None : last;
    }

    private static Refusal Exchange(World world, Entity old, BuildingType type)
    {
        var refusal = Demolishing.CheckReplace(world, old, type);
        return refusal == Refusal.None
            ? Demolishing.Start(world, old, Demolishing.Successor(world.Get<Building>(old), type))
            : refusal;
    }

    private static Refusal Assign(World world, Entity person, Entity workplace)
    {
        if (!world.TryGet<Citizen>(person, out var citizen) || !world.TryGet<Building>(workplace, out var building))
        {
            return Refusal.Gone;
        }
        if (!Body.IsAdult(citizen, world.Now))
        {
            return Refusal.TooYoung;
        }
        if (world.Has<Controlled>(person))
        {
            return Refusal.UnderControl;
        }
        if (building.Kind.Jobs == 0 || world.Has<Demolition>(workplace))
        {
            return Refusal.NoJobs;
        }
        var others = HireSystem.Workers(world, workplace).Where(worker => worker != person).ToArray();
        if (others.Length >= building.Kind.Jobs)
        {
            var leaver = others.FirstOrDefault(worker => !world.Get<Job>(worker).ByOrder && !world.Has<Controlled>(worker));
            if (leaver == default)
            {
                return Refusal.NoJobs;
            }
            world.Remove<Job>(leaver);
            Stop(world, leaver);
        }
        world.Set(person, new Job(workplace.Id, true));
        Stop(world, person);
        return Refusal.None;
    }

    private static Refusal Leave(World world, Entity person)
    {
        if (!world.Has<Job>(person))
        {
            return Refusal.NoJobs;
        }
        if (world.Has<Controlled>(person))
        {
            return Refusal.UnderControl;
        }
        world.Remove<Job>(person);
        Stop(world, person);
        return Refusal.None;
    }

    private static Refusal SendTo(World world, Entity person, Errand errand)
    {
        if (!world.TryGet<Citizen>(person, out var citizen))
        {
            return Refusal.Gone;
        }
        if (!Body.IsAdult(citizen, world.Now))
        {
            return Refusal.TooYoung;
        }
        if (world.Has<Controlled>(person))
        {
            return Refusal.UnderControl;
        }
        var refusal = OrderCheck.Errand(world, person, errand);
        if (refusal != Refusal.None)
        {
            return refusal;
        }
        Stop(world, person);
        world.Set(person, errand);
        return Refusal.None;
    }

    private static Refusal Act(World world, Entity person, Act act)
    {
        if (!world.Has<Citizen>(person))
        {
            return Refusal.Gone;
        }
        var refusal = ActionRules.Start(world, person, act);
        if (refusal == Refusal.None)
        {
            world.Remove<Errand>(person);
            world.Remove<Stay>(person);

            // A body under direct control stays for as long as the player wants.
            if (act is { Deed: Deed.Walk, Target: 0 } && !world.Has<Controlled>(person))
            {
                world.Set(person, new Stay(0));
            }
        }
        return refusal;
    }

    private static Refusal Control(World world, Entity person)
    {
        if (!world.TryGet<Citizen>(person, out var citizen))
        {
            return Refusal.Gone;
        }
        if (!Body.IsAdult(citizen, world.Now))
        {
            return Refusal.TooYoung;
        }
        Stop(world, person);
        world.Set(person, new Controlled());
        return Refusal.None;
    }

    private static Refusal Release(World world, Entity person)
    {
        if (!world.Has<Controlled>(person))
        {
            return Refusal.Gone;
        }
        world.Remove<Controlled>(person);

        // Without an errand, nobody would know that this person still works on the tree.
        Stop(world, person);
        return Refusal.None;
    }

    // The goods stay in the hands. The plan finds a place for them.
    private static void Stop(World world, Entity person)
    {
        world.Remove<Errand>(person);
        world.Remove<Doing>(person);
        world.Remove<Stay>(person);
    }
}
