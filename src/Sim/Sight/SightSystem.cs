using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Terrain;

namespace Terra.Sim.Sight;

/// <summary>
/// Each city looks around once in a second, and each one in another tick. A person on the way to another city keeps the
/// news, and the own city hears them when the way is over.
/// </summary>
public sealed class SightSystem : ISystem
{
    /// <summary>The ticks between two looks of one viewer.</summary>
    public const int Round = World.TicksPerSecond;

    private readonly Eyes _eyes = new();

    public void Tick(World world)
    {
        if (Vision.Of(world).IsAbsolute)
        {
            return;
        }
        var cities = Ownership.Cities(world);
        for (var i = 0; i < cities.Count; i++)
        {
            if ((world.Now + i) % Round == 0)
            {
                Look(world, cities[i]);
            }
        }
        foreach (var (person, _) in world.All<Journey>())
        {
            if ((world.Now + person.Id) % Round == 0)
            {
                Travel(world, person);
            }
        }
        foreach (var (person, story) in world.All<SightMap>())
        {
            if (world.Has<Citizen>(person) && !world.Has<Journey>(person))
            {
                world.Remove<SightMap>(person);
                Change(world, Ownership.Of(world, person), map => map.Hear(story, world.Now));
            }
        }
    }

    internal void LookAll(World world)
    {
        foreach (var city in Ownership.Cities(world))
        {
            Look(world, city);
        }
    }

    /// <summary>What a messenger tells about the own city: the land around its first building, with the other buildings there.</summary>
    internal SightMap Story(World world, int teller, int listener)
    {
        _eyes.Open(world);
        if (JourneySteps.Center(world, teller) is { } center)
        {
            _eyes.Add(world.Get<Position>(center), Eyes.Story);
        }
        return See(world, SightMap.Of(Placement.TheLand(world)), listener);
    }

    private void Look(World world, int city)
    {
        _eyes.Open(world);
        // Not the lists of Ownership: a large city would make a new one in each look.
        foreach (var (person, _) in world.All<Citizen>())
        {
            if (Ownership.Of(world, person) == city && !world.Has<Journey>(person))
            {
                _eyes.AddPerson(world.Get<Position>(person), world.Now);
            }
        }
        foreach (var (entity, building) in world.All<Building>())
        {
            if (Ownership.Of(world, entity) == city && !building.Kind.Open && !world.Has<Site>(entity))
            {
                _eyes.AddHouse(building.Middle, world.Now);
            }
        }
        Change(world, city, map => See(world, map, city));
        foreach (var (person, journey) in world.All<Journey>())
        {
            var home = Ownership.Of(world, person);
            if (journey.Host == city && journey.Stage is Stage.Wait or Stage.Deliver or Stage.Collect && !Sights.Knows(world, city, home))
            {
                var story = Story(world, home, city);
                Change(world, city, map => map.Hear(story, world.Now));
            }
        }
    }

    private void Travel(World world, Entity person)
    {
        _eyes.Open(world);
        _eyes.AddPerson(world.Get<Position>(person), world.Now);
        Change(world, person.Id, map => See(world, map, Ownership.Of(world, person)));
    }

    // The city needs no memory of its own buildings.
    private SightMap See(World world, SightMap map, int city)
    {
        var view = _eyes.View;
        List<KnownBuilding> others = [];
        foreach (var (entity, building) in world.All<Building>())
        {
            if (view[map.Square(building.Middle)] && Ownership.Of(world, entity) is var owner && owner != city)
            {
                others.Add(new(entity.Id, owner, building, !world.Has<Site>(entity)));
            }
        }
        return map.See(view, world.Now, others);
    }

    // The screen reads the map again after each change, so an equal one is not a change.
    private static void Change(World world, int viewer, Func<SightMap, SightMap> change)
    {
        var holder = Sights.Holder(world, viewer);
        var isNew = !world.TryGet<SightMap>(holder, out var before);
        var map = isNew ? SightMap.Of(Placement.TheLand(world)) : before;
        var next = change(map);
        if (isNew || !ReferenceEquals(next, map))
        {
            world.Set(holder, next);
        }
    }
}
