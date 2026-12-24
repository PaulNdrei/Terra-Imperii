using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Paths;
using Terra.Sim.Sight;
using Terra.Sim.Terrain;

namespace Terra.Sim.Diplomacy;

/// <summary>Where a person goes who only looks. It is a component of the person, beside the <see cref="Journey"/>.</summary>
/// <param name="Place">The person turns back as soon as this place is in view.</param>
/// <param name="City">For a search: the city. The person also turns back at its first building.</param>
/// <param name="IsSearch">Nobody knows yet where the city lives.</param>
public sealed record Lookout(Position Place, int City = 0, bool IsSearch = false);

/// <summary>A computer city sends people to look, as a player does.</summary>
internal static class Scouts
{
    private const int Day = Calendar.TicksPerDay;

    /// <summary>The people who search for another city at the same time.</summary>
    private const int Searchers = 4;

    /// <summary>In cells. Another city needs its own land, so nobody looks for it nearer than this.</summary>
    private const int Nearest = 60;
    private const int Usual = 120;
    private const int Spacing = 12;

    /// <summary>In cells. Two searchers go in different directions.</summary>
    private const int Apart = 60;

    /// <summary>In cells. A new building can stand on the place, and then the person goes to its side.</summary>
    private const int Wide = 12;

    /// <summary>In millimetres. Each city lives near fresh water.</summary>
    private const int FarWater = 220_000;

    /// <summary>Later than this after the start, a searcher begins no new way and goes home to drink and sleep.</summary>
    private const int LongSearch = Day * 2 / 3;

    /// <summary>After this time without a look, the news about a place are old.</summary>
    private const int Old = Day / 2;

    /// <summary>Somebody goes to look at a wrong which nobody saw for a day, or searches for the other city.</summary>
    public static void Send(World world, Ways ways, int city, int other)
    {
        if (Vision.Of(world).IsAbsolute)
        {
            return;
        }
        if (!Outlook.Knows(world, city, other))
        {
            Search(world, ways, city, other);
            return;
        }
        var old = Grievances.Of(world, city, other).Select(item => item.Grievance)
            .FirstOrDefault(wrong => wrong.Place != 0 && wrong.Talks != Talks.Settled && !(Outlook.Age(world, city, wrong.At) < Day));
        if (old != null)
        {
            if (Out(world, city).Length == 0)
            {
                Send(world, city, new(old.At));
            }
        }
    }

    /// <summary>
    /// Nobody of the city looked at the place in the last half of a day, and somebody goes there now. When nobody can go, it is
    /// false: the city then trusts its old picture of the place, because its people cannot wait all winter for wood.
    /// </summary>
    public static bool IsLooking(World world, int city, Position place)
    {
        if (Outlook.Age(world, city, place) < Old)
        {
            return false;
        }
        var busy = Out(world, city);
        return busy.Any(other => !other.IsSearch && Distance(Cell.Of(other.Place), Cell.Of(place)) <= Wide)
            || (busy.All(other => other.IsSearch) && !Clock.IsWinter(world.Now) && !Clock.IsNight(world.Now) && Send(world, city, new(place)));
    }

    private static Lookout[] Out(World world, int city) =>
    [
        .. Ownership.All<Journey>(world, city).Where(item => item.Component.Purpose == Purpose.Look && world.Has<Lookout>(item.Entity))
            .Select(item => world.Get<Lookout>(item.Entity)),
    ];

    private static void Search(World world, Ways ways, int city, int other)
    {
        var busy = Out(world, city);
        if (busy.Count(lookout => lookout.IsSearch) < Searchers && Goal(world, ways, city, null, busy) is { } goal)
        {
            Send(world, city, new(goal, other, true));
        }
    }

    // Grass near fresh water, where nobody of the city looked in the last days. On land that nobody ever saw, each place is as
    // good as another one: only the walk there says if a way exists. A searcher who is out already takes the next place
    // from there.
    private static Position? Goal(World world, Ways ways, int city, Entity? person, Lookout[] busy)
    {
        bool IsOpen(Land land, Cell cell) => Sights.IsUnknown(world, city, cell)
            || (land.StepCost(cell.C, cell.R) > 0 && land.GroundAt(cell.Center.X, cell.Center.Z) == Ground.Grass
                && land.FreshWaterDistance(cell.Center.X, cell.Center.Z) < FarWater);
        bool IsNew(Position at) => !(Outlook.Age(world, city, at) < 4 * Day)
            && (person is not { } searcher || Sights.Of(world, searcher.Id, at) != View.Seen && !(Outlook.Age(world, searcher.Id, at) < 4 * Day));
        var from = person is { } walker ? Cell.Of(world.Get<Position>(walker)) : (Cell?)null;
        var land = Placement.TheLand(world);
        var home = Cell.Of(Ownership.Middle(world, city));
        List<(int Score, Cell Cell)> all = [];
        for (var r = Spacing; r < land.Rows - Spacing; r += Spacing)
        {
            for (var c = Spacing; c < land.Columns - Spacing; c += Spacing)
            {
                var cell = new Cell(c, r);
                var (at, apart) = (cell.Center, Distance(home, cell));
                if (apart >= Nearest && IsOpen(land, cell) && IsNew(at) && busy.All(other => Distance(Cell.Of(other.Place), cell) >= Apart))
                {
                    all.Add((Math.Abs(apart - Usual) + (from is { } near ? Distance(near, cell) : 0) + world.Random.Next(Spacing), cell));
                }
            }
        }
        foreach (var (_, cell) in all.OrderBy(item => item.Score))
        {
            if (ways.CanReach(world, from ?? home, cell))
            {
                return cell.Center;
            }
        }
        return null;
    }

    private static bool Send(World world, int city, Lookout lookout) =>
        Envoys.Send(world, city, new(city, Purpose.Look, 0, Stage.Go, world.Now, Load.None, Load.None), lookout);

    private static int Distance(Cell a, Cell b) => Math.Max(Math.Abs(a.C - b.C), Math.Abs(a.R - b.R));

    /// <summary>The next step of a person who looks, or null when the person saw enough.</summary>
    public static Act? Next(World world, Ways ways, Entity person)
    {
        if (!world.TryGet<Lookout>(person, out var lookout))
        {
            return null;
        }
        if (!SawEnough(world, person, lookout) && Toward(world, ways, person, lookout.Place) is { } way)
        {
            return way;
        }
        if (!lookout.IsSearch || Sights.Knows(world, person.Id, lookout.City) || world.Now - world.Get<Journey>(person).Since > LongSearch)
        {
            return null;
        }
        // Nobody lives here. The next place is near, and the way home is long.
        var city = Ownership.Of(world, person);
        Lookout[] others = [.. Out(world, city).Where(other => other != lookout)];
        if (Goal(world, ways, city, person, others) is not { } goal)
        {
            return null;
        }
        world.Set(person, lookout with { Place = goal });
        return Toward(world, ways, person, goal);
    }

    /// <summary>The person is on the way and has something new in view. So nobody walks up to the wall of a house that is visible from far.</summary>
    public static void LookUp(World world, Entity person)
    {
        if (world.TryGet<Journey>(person, out var journey) && journey is { Purpose: Purpose.Look, Stage: Stage.Go }
            && world.TryGet<Lookout>(person, out var lookout) && SawEnough(world, person, lookout))
        {
            world.Remove<Doing>(person);
        }
    }

    /// <summary>To the place, or to an open place near it. It is null at the end of the way.</summary>
    public static Act? Toward(World world, Ways ways, Entity person, Position place)
    {
        var (at, goal) = (Cell.Of(world.Get<Position>(person)), Cell.Of(place));
        for (var ring = 0; ring <= Wide; ring += 2)
        {
            for (var i = 0; i < 9; i++)
            {
                var cell = new Cell(goal.C + (((i % 3) - 1) * ring), goal.R + (((i / 3) - 1) * ring));
                if (ways.CanReach(world, at, cell))
                {
                    return at == cell ? null : Act.WalkTo(cell.Center);
                }
            }
        }
        return null;
    }

    private static bool SawEnough(World world, Entity person, Lookout lookout) =>
        (lookout.IsSearch && Sights.Knows(world, person.Id, lookout.City)) || Sights.Of(world, person.Id, lookout.Place) == View.Seen;
}
