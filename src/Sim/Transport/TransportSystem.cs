using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;

namespace Terra.Sim.Transport;

/// <summary>
/// Gives each resting place its carrier, moves each carrier behind its leader, and lets it stand when nobody leads it any
/// more, whatever the reason.
/// </summary>
public sealed class TransportSystem(Ways ways) : ISystem
{
    private const int Interval = 10;

    // In millimetres of a tick. People push a cart out of the way of a new wall.
    private const int Push = 100;

    public void Tick(World world)
    {
        if (world.Now % Interval == 0)
        {
            foreach (var city in Ownership.Cities(world))
            {
                foreach (var type in Culture.PeopleOf(world, city).Carriers)
                {
                    Settle(world, city, type);
                }
            }
        }
        foreach (var (entity, carrier) in world.All<Carrier>())
        {
            var leader = new Entity(carrier.Leader);
            if (carrier.Leader == 0)
            {
                MakeRoom(world, entity, carrier);
            }
            else if (!Carriers.MayLead(world, leader, entity))
            {
                world.Set(entity, carrier with { Leader = 0 });
            }
            else if (world.Get<Position>(leader) is var at && at != carrier.Poles)
            {
                world.Set(entity, Hitch.Behind(world, ways.For(carrier.Kind.Travel), world.Get<Position>(entity), at, carrier.Kind.Pole));
                world.Set(entity, carrier with { Poles = at });
            }
        }
    }

    // Each ready building of the row has one. A carrier whose home is gone is the first choice.
    private void Settle(World world, int city, CarrierType type)
    {
        var kind = CarrierKinds.Of(type);
        var own = Ownership.All<Carrier>(world, city);
        foreach (var (entity, building) in Ownership.All<Building>(world, city))
        {
            if (building.Type != kind.Rest || !Storage.IsReady(world, entity) || HasOne(own, type, entity))
            {
                continue;
            }
            foreach (var (stray, carrier) in own)
            {
                if (carrier.Type == type && !world.Has<Building>(new(carrier.Home)))
                {
                    world.Set(stray, carrier with { Home = entity.Id });
                    return;
                }
            }
            if (Rests.Find(world, ways, building, kind.Travel) is { } place)
            {
                Create(world, city, type, entity, building, place);
            }
        }
    }

    // Apart, because its question is new memory, and most buildings are no resting place.
    private static bool HasOne(IReadOnlyList<(Entity Entity, Carrier Component)> own, CarrierType type, Entity home) =>
        own.Any(item => item.Component.Type == type && item.Component.Home == home.Id);

    // It looks away from the door, as if somebody just left it there.
    private static void Create(World world, int city, CarrierType type, Entity home, Building building, Cell place)
    {
        var (east, south) = (building.Entrance.C - place.C, building.Entrance.R - place.R);
        var toDoor = Math.Abs(east) >= Math.Abs(south) ? new Cell(place.C + Math.Sign(east), place.R) : new Cell(place.C, place.R + Math.Sign(south));
        var entity = world.Create();
        world.Set(entity, Hitch.Follow(toDoor.Center, place.Center, CarrierKinds.Of(type).Pole));
        world.Set(entity, new Carrier(type, home.Id, 0, Good.None, 0, place.Center));
        Ownership.Give(world, entity, city);
    }

    // A house can go up where a cart stands. People pull it out through the door, so nothing is lost.
    private void MakeRoom(World world, Entity entity, Carrier carrier)
    {
        var wheels = world.Get<Position>(entity);
        if (ways.Cost(world, Cell.Of(carrier.Poles)) > 0 && ways.Cost(world, Cell.Of(wheels)) > 0)
        {
            return;
        }
        foreach (var (_, building) in world.All<Building>())
        {
            if (building.Kind.Open || (!building.Covers(Cell.Of(carrier.Poles)) && !building.Covers(Cell.Of(wheels))))
            {
                continue;
            }
            var (door, outside) = (building.Door, building.Entrance);
            var goal = new Cell((2 * outside.C) - door.C, (2 * outside.R) - door.R).Center;
            var poles = Hitch.Toward(carrier.Poles, goal, Push);
            world.Set(entity, Hitch.Follow(wheels, poles, carrier.Kind.Pole));
            world.Set(entity, carrier with { Poles = poles });
            return;
        }
    }
}
