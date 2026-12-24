using Terra.Play.Cities;
using Terra.Sim.Borders;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Homes;
using Terra.Sim.Moods;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;

namespace Terra.Play.Wishes;

/// <summary>
/// Finds what families lack, from the real reasons of their mood, and a real place for it. So a wish is always true and
/// possible. A person who is hungry, cold or ill has no such wish: the warnings speak then.
/// </summary>
public static class PeopleWishes
{
    // The reason that the building gives, and how many homes must ask for it. A temple for one family is too much.
    private static readonly (BuildingType Build, MoodCause Gives, int Homes)[] Kinds =
    [
        (BuildingType.Well, MoodCause.WaterNear, 2),
        (BuildingType.Market, MoodCause.Market, 3),
        (BuildingType.Temple, MoodCause.Temple, 3),
        (BuildingType.BrickHouse, MoodCause.GoodHome, 1),
    ];

    private static readonly MoodCause[] Troubles = [MoodCause.Hungry, MoodCause.Thirsty, MoodCause.Cold, MoodCause.Ill];

    // In cells. The search is wide enough for a full quarter, and still a short walk.
    private const int Farthest = 26;
    private const int Nearest = 3;
    private const int MostAnchors = 3;

    // The straight way for a well, in metres. The walk decides later.
    private const int NearWell = MoodSystem.NearWater;

    // The walk goes from door to door, and the straight way from middle to middle. So the walk can be shorter.
    private const int Doors = 8;

    /// <summary>At most one wish for each kind of building. It can take longer than one picture, so give it a copy of the world.</summary>
    /// <param name="world">The world, or a copy.</param>
    /// <param name="kept">The key of a wish from a save. Its building can be ready while the homes do not use it yet.</param>
    public static IReadOnlyList<PeopleWish> Find(World world, string kept = "")
    {
        var search = new Search(world);
        return [.. Kinds.Select(kind => search.Find(kind.Build, kind.Gives, kind.Homes, kept == PeopleWish.KeyOf(kind.Build))).OfType<PeopleWish>()];
    }

    internal static bool Has(Household home, BuildingType build) => build switch
    {
        BuildingType.Well => home.WaterMetres <= MoodSystem.NearWater,
        BuildingType.Temple => home.HasTemple,
        BuildingType.Market => home.HasMarket,
        _ => false,
    };

    /// <summary>None of the adults in these homes is free of the worse troubles. It is false when nobody lives there.</summary>
    internal static bool AreAllInTrouble(World world, IReadOnlyList<int> homes)
    {
        var adults = world.Ours<Resident>().Where(item => homes.Contains(item.Component.Home) && IsAdult(world, item.Entity)).ToArray();
        return adults.Length > 0 && adults.All(item => Mood.Of(world, item.Entity).Reasons.Items.Any(reason => Troubles.Contains(reason.Cause)));
    }

    /// <summary>An adult has a worse trouble, so the search can miss a wish that comes back later.</summary>
    internal static bool HasTrouble(World world) => world.Ours<Citizen>().Any(item =>
        IsAdult(world, item.Entity) && Mood.Of(world, item.Entity).Reasons.Items.Any(reason => Troubles.Contains(reason.Cause)));

    private static bool IsAdult(World world, Entity person) => world.TryGet<Citizen>(person, out var citizen) && Body.IsAdult(citizen, world.Now);

    /// <summary>An adult has no comfortable home.</summary>
    internal static bool HasSimpleLife(World world) => world.Ours<Citizen>().Any(item => Body.IsAdult(item.Component, world.Now)
        && !(world.TryGet<Resident>(item.Entity, out var resident) && world.Has<Building>(new(resident.Home)) && IsComfortable(world, new(resident.Home))));

    /// <summary>The buildings of this kind that people can use now.</summary>
    internal static IEnumerable<(Entity Entity, Building Building)> Ready(World world, BuildingType build) => world.Ours<Building>()
        .Where(item => item.Component.Type == build && Storage.IsReady(world, item.Entity)).Select(item => (item.Entity, item.Component));

    /// <summary>How many of the homes a building here serves. A better home can stand anywhere.</summary>
    internal static int CountHelped(World world, Building place, IReadOnlyList<int> homes)
    {
        if (place.Type == BuildingType.BrickHouse)
        {
            return homes.Count;
        }
        var ways = new Ways();
        return homes.Count(home => world.TryGet<Building>(new(home), out var building) && IsNear(place, building)
            && (place.Type != BuildingType.Well || (ways.CanReach(world, building.Entrance, place.Entrance) && Walk(world, ways, building.Entrance, place.Entrance) <= NearWell)));
    }

    private static long Walk(World world, Ways ways, Cell from, Cell to) => ways.Distance(world, from, to) * (long)Land.CellSize / 10_000;

    private static bool IsComfortable(World world, Entity home) => HomeKinds.Of(world.Get<Building>(home).Type) is { Comfort: > 0 };

    private static bool IsNear(Building place, Building home) =>
        Metres(place.Middle, home.Middle) <= (place.Type == BuildingType.Well ? NearWell + Doors : HomeSystem.ServiceMetres);

    private static int Metres(Position a, Position b) =>
        (int)(Math.Sqrt(Math.Pow(a.X - (double)b.X, 2) + Math.Pow(a.Z - (double)b.Z, 2)) / 1000);

    private sealed class Search(World world)
    {
        private readonly Ways _ways = new();
        private readonly Territory _territory = new();
        // A door at the road is good, so only the other buildings need a lane.
        private readonly Building[] _buildings = [.. world.All<Building>().Select(item => item.Component).Where(building => !building.Kind.Open)];
        private readonly HashSet<Cell> _trees = [.. world.All<Tree>().Select(item => Cell.Of(world.Get<Position>(item.Entity)))];
        private readonly ILookup<int, Entity> _people = world.Ours<Resident>().ToLookup(item => item.Component.Home, item => item.Entity);

        public PeopleWish? Find(BuildingType build, MoodCause gives, int least, bool isKept)
        {
            (int Home, Building Building, int Asker)[] lack = [.. world.Ours<Household>()
                .Where(item => build == BuildingType.BrickHouse ? !IsComfortable(world, item.Entity) : !Has(item.Component, build))
                .Select(item => (item.Entity.Id, world.Get<Building>(item.Entity), Asker(item.Entity.Id, gives)))
                .Where(item => item.Item3 != 0)];

            foreach (var (entity, building) in isKept ? Ready(world, build).Reverse() : [])
            {
                var helped = lack.Where(home => Helps(building, home.Building)).ToArray();
                if (helped.Length >= least && !(build == BuildingType.BrickHouse && world.Has<Household>(entity)))
                {
                    return Make(build, helped[0].Asker, helped, building) is var wish
                        ? wish with { Old = [.. wish.Old.Where(id => id != entity.Id)], Good = [entity.Id] }
                        : null;
                }
            }

            // The homes notice a new building up to a minute later. Nobody asks for a second one in that time.
            var ready = Ready(world, build).Select(item => item.Building).ToArray();
            lack = build == BuildingType.BrickHouse ? lack : [.. lack.Where(home => !ready.Any(place => Helps(place, home.Building)))];
            if (lack.Length < least || (build == BuildingType.BrickHouse && HasEmptyComfort()))
            {
                return null;
            }
            // Around the homes with the most neighbors who lack the same, one building helps the most people.
            var anchors = lack.OrderByDescending(home => lack.Count(other => Metres(home.Building.Middle, other.Building.Middle) <= NearWell))
                .ThenBy(home => home.Home).Take(MostAnchors);
            PeopleWish? inForest = null;
            foreach (var anchor in anchors)
            {
                foreach (var place in Places(build, Cell.Of(anchor.Building.Middle), place =>
                    (build == BuildingType.BrickHouse || lack.Count(home => IsNear(place, home.Building)) >= least) && (inForest is null || !HasTree(place))))
                {
                    var helped = lack.Where(home => Helps(place, home.Building)).ToArray();
                    if (helped.Length >= least)
                    {
                        var speaker = helped.Any(home => home.Home == anchor.Home) ? anchor : helped[0];
                        var wish = Make(build, speaker.Asker, helped, place);
                        if (!HasTree(place))
                        {
                            return wish;
                        }

                        // People can cut the trees, but open ground is better.
                        inForest ??= wish;
                    }
                }
            }
            return inForest;
        }

        private PeopleWish Make(BuildingType build, int asker, (int Home, Building Building, int Asker)[] helped, Building place) =>
            new PeopleWish(build, asker, [.. helped.Select(home => home.Home)], place)
            {
                Old = [.. world.Ours<Building>().Where(item => item.Component.Type == build && !world.Has<Site>(item.Entity)).Select(item => item.Entity.Id)],
            }.Judge(world);

        // A family moves there soon, so nobody needs to build another one.
        private bool HasEmptyComfort() => world.Ours<Building>().Any(item =>
            HomeKinds.Of(item.Component.Type) is { Comfort: > 0 } && Storage.IsReady(world, item.Entity) && !world.Has<Household>(item.Entity));

        // An adult who lacks this reason and has no worse trouble, or 0.
        private int Asker(int home, MoodCause gives) => _people[home].Where(person =>
            IsAdult(world, person) && !world.Has<Leaving>(person)
            && Mood.Of(world, person).Reasons.Items is { Count: > 0 } reasons
            && !reasons.Any(reason => reason.Cause == gives || Troubles.Contains(reason.Cause))).Select(person => person.Id).FirstOrDefault();

        // The walk to a well counts, and for the others the straight way. These are the rules of the homes.
        private bool Helps(Building place, Building home) => place.Type switch
        {
            BuildingType.BrickHouse => true,
            BuildingType.Well => IsNear(place, home)
                && _ways.CanReach(world, home.Entrance, place.Entrance)

                // One map of the ways to a home serves all places. Only a good place needs its own map.
                && IsShortWalk(place.Entrance, home.Entrance) && IsShortWalk(home.Entrance, place.Entrance),
            _ => IsNear(place, home),
        };

        private bool IsShortWalk(Cell from, Cell to) => Walk(world, _ways, from, to) <= NearWell;

        // What the player already builds here comes first. Then the free places, the nearest ones first.
        private IEnumerable<Building> Places(BuildingType build, Cell around, Func<Building, bool> isWanted)
        {
            foreach (var (site, building) in world.Ours<Building>())
            {
                if (building.Type == build && world.Has<Site>(site))
                {
                    yield return building;
                }
            }
            var plan = Culture.Plan(world, build, 0, 0, 0);
            for (var ring = Nearest; ring <= Farthest; ring++)
            {
                for (var i = 0; i < 8 * ring; i += 2)
                {
                    // The front looks at the homes.
                    var (side, along) = (i / (2 * ring), (i % (2 * ring)) - ring);
                    var (c, r) = side switch { 0 => (along, -ring), 1 => (ring, along), 2 => (-along, ring), _ => (-ring, -along) };
                    var place = plan with { Column = around.C + c, Row = around.R + r, Turn = side };
                    if (isWanted(place) && _buildings.All(other => HasLane(place, other)) && Placement.Check(world, place, Ownership.FirstCity) == Refusal.None
                        && IsOurs(Cell.Of(place.Middle))
                        && _ways.CanReach(world, around, place.Entrance))
                    {
                        yield return place;
                    }
                }
            }
        }

        private bool HasTree(Building place) => place.Cells().Any(_trees.Contains);

        private bool IsOurs(Cell cell) => _territory.At(world, cell) is null or Ownership.FirstCity;

        // One free cell between two buildings, so nobody loses the way.
        private static bool HasLane(Building place, Building other) =>
            place.Column > other.Column + other.Columns || other.Column > place.Column + place.Columns
            || place.Row > other.Row + other.Rows || other.Row > place.Row + place.Rows;
    }
}
