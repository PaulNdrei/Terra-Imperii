using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Goods;
using Terra.Sim.Living;
using Terra.Sim.Paths;
using Terra.Sim.Work;

namespace Terra.Sim.Homes;

/// <summary>Gives each family a home, and looks at what is near each home.</summary>
public sealed class HomeSystem(Ways ways) : ISystem
{
    private const int Interval = 100;
    private const int LookAround = 600;

    /// <summary>A temple or a market serves the homes in this distance, in metres.</summary>
    public const int ServiceMetres = 100;

    private readonly Springs _springs = new(ways);

    public void Tick(World world)
    {
        if (world.Now % Interval != 0)
        {
            return;
        }
        foreach (var city in Ownership.Cities(world))
        {
            Tick(world, city);
        }
    }

    private void Tick(World world, int city)
    {
        var homes = new HomeList(world, city);
        var units = FamilyUnits.All(world, city);
        var hasMoved = false;
        foreach (var unit in units)
        {
            hasMoved |= Settle(homes, unit, hasMoved);
        }
        Describe(world, city, homes);
    }

    /// <summary>The straight way between two buildings, in metres.</summary>
    internal static int Metres(Building a, Building b)
    {
        long dx = a.Middle.X - b.Middle.X;
        long dz = a.Middle.Z - b.Middle.Z;
        return (int)(WholeMath.Root((dx * dx) + (dz * dz)) / 1000);
    }

    // It is true when a family that had a home moved to a better one. Only one family does this at a time.
    private static bool Settle(HomeList homes, IReadOnlyList<Entity> unit, bool hasMoved)
    {
        var home = homes.HomeOf(unit[0]);
        var isTogether = home != 0 && unit.All(person => homes.HomeOf(person) == home);
        if (isTogether && (hasMoved || homes.Better(unit, home) is not { } better))
        {
            return false;
        }
        if (isTogether)
        {
            homes.Move(unit, homes.Better(unit, home)!.Value);
            return true;
        }
        if (homes.Room(unit) is { } room)
        {
            homes.Move(unit, room);
            return false;
        }
        // No home is large enough: better a bed for some than for nobody.
        foreach (var person in unit)
        {
            if (homes.HomeOf(person) == 0 && homes.Room([person]) is { } bed)
            {
                homes.Move([person], bed);
            }
        }
        return false;
    }

    private void Describe(World world, int city, HomeList homes)
    {
        var hasBread = Ownership.All<Stock>(world, city).Any(item =>
            item.Component.Held[Good.Bread] > 0 && !world.Has<Site>(item.Entity) && Storage.Offers(world, item.Entity, Good.Bread));
        // A home that somebody takes down has no family any more, so carriers can empty its pantry.
        foreach (var (home, _) in Ownership.All<Household>(world, city))
        {
            if (!Storage.IsReady(world, home))
            {
                world.Remove<Household>(home);
            }
        }
        foreach (var (home, building, people) in homes.All())
        {
            if (people == 0)
            {
                world.Remove<Household>(home);
                continue;
            }
            var isKnown = world.TryGet<Household>(home, out var known);
            var next = isKnown && world.Now % LookAround != 0
                ? known with { People = people, EatsGrain = !hasBread }
                : new Household(
                    people,
                    !hasBread,
                    _springs.Metres(world, building.Entrance, city),
                    IsNear(world, city, building, BuildingType.Temple),
                    IsNear(world, city, building, BuildingType.Market));
            if (next != known)
            {
                world.Set(home, next);
            }
        }
    }

    private static bool IsNear(World world, int city, Building home, BuildingType type)
    {
        foreach (var (entity, building) in Ownership.All<Building>(world, city))
        {
            if (building.Type == type && Storage.IsReady(world, entity) && Metres(home, building) <= ServiceMetres)
            {
                return true;
            }
        }
        return false;
    }
}

/// <summary>The homes and their people at one moment.</summary>
internal sealed class HomeList
{
    /// <summary>A longer walk to work is a reason to move, in metres.</summary>
    private const int FarWork = 100;

    private readonly World _world;
    private readonly List<(Entity Home, Building Building, HomeKind Kind)> _homes = [];
    private readonly Dictionary<int, int> _people = [];

    public HomeList(World world, int city)
    {
        _world = world;
        foreach (var (entity, building) in Ownership.All<Building>(world, city))
        {
            if (HomeKinds.Of(building.Type) is { } kind && Storage.IsReady(world, entity))
            {
                _homes.Add((entity, building, kind));
                _people[entity.Id] = 0;
            }
        }
        foreach (var (person, resident) in Ownership.All<Resident>(world, city))
        {
            if (!_people.TryGetValue(resident.Home, out var people))
            {
                world.Remove<Resident>(person);
                continue;
            }
            _people[resident.Home] = people + 1;
        }
    }

    public int FreeBeds => _homes.Sum(home => Math.Max(0, home.Kind.Beds - _people[home.Home.Id]));

    public IEnumerable<(Entity Home, Building Building, int People)> All() =>
        _homes.Select(home => (home.Home, home.Building, _people[home.Home.Id]));

    public int HomeOf(Entity person) => _world.TryGet<Resident>(person, out var resident) ? resident.Home : 0;

    /// <summary>The best home with a bed for each of them, or null. Of two equal ones, the home that they know.</summary>
    public Entity? Room(IReadOnlyList<Entity> unit) => Best(unit, (home, free) => free >= unit.Count);

    /// <summary>The most people of one new family for whom a home has beds.</summary>
    public int LargestRoom => _homes.Count == 0 ? 0 : _homes.Max(home => home.Kind.Beds - _people[home.Home.Id]);

    /// <summary>
    /// A home with more comfort, an empty home for a family that shares its home with another one, or a home much
    /// nearer to a far workplace.
    /// </summary>
    public Entity? Better(IReadOnlyList<Entity> unit, int now)
    {
        var comfort = _homes.First(home => home.Home.Id == now).Kind.Comfort;
        var shares = unit.Count > 1 && _people[now] > unit.Count;
        List<Building> work = [];
        foreach (var person in unit)
        {
            if (_world.TryGet<Job>(person, out var job) && _world.TryGet<Building>(new(job.Workplace), out var workplace))
            {
                work.Add(workplace);
            }
        }
        var walk = work.Sum(place => HomeSystem.Metres(_world.Get<Building>(new(now)), place));
        var isFar = walk > FarWork * work.Count;
        return Best(unit, (home, free) => home.Home.Id != now && free >= unit.Count
            && (home.Kind.Comfort > comfort || (home.Kind.Comfort == comfort
                && ((shares && _people[home.Home.Id] == 0)
                    // Half of the way at most: else two workplaces pull the family back and forth.
                    || (isFar && work.Sum(place => HomeSystem.Metres(home.Building, place)) * 2 <= walk)))));
    }

    public void Move(IReadOnlyList<Entity> unit, Entity home)
    {
        foreach (var person in unit)
        {
            var before = HomeOf(person);
            if (before != 0)
            {
                _people[before]--;
            }
            _people[home.Id]++;
            _world.Set(person, new Resident(home.Id));
        }
    }

    private Entity? Best(IReadOnlyList<Entity> unit, Func<(Entity Home, Building Building, HomeKind Kind), int, bool> fits)
    {
        Entity? best = null;
        var bestScore = int.MinValue;
        foreach (var home in _homes)
        {
            var own = unit.Count(person => HomeOf(person) == home.Home.Id);
            var free = home.Kind.Beds - _people[home.Home.Id] + own;
            var score = (home.Kind.Comfort * 10) + own;
            if (score > bestScore && fits(home, free))
            {
                (best, bestScore) = (home.Home, score);
            }
        }
        return best;
    }
}
