using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Farming;
using Terra.Sim.Terrain;

namespace Terra.Sim.Paths;

/// <summary>
/// Finds the way for everybody. It is a cache: each answer depends only on the land and the buildings, so it is not
/// part of the state. The systems of one world share one.
/// </summary>
public sealed class Ways
{
    // A fixed number of fields is a trap: with more goals than that, each walker throws away the field of another one.
    private const int KeepTicks = 300;

    /// <summary>A change of the map reaches the plans of all walkers after this time, at most.</summary>
    internal const int NewsTicks = 200;

    /// <summary>Knows every change of the map.</summary>
    private const long Now = long.MaxValue;

    // The usual fields hear of a change at the beat of their goal. The fresh ones are for the walkers who met a wall
    // before that, and they know everything.
    private readonly Dictionary<int, FlowField> _fields = [];
    private readonly Dictionary<int, FlowField> _fresh = [];
    private World? _world;
    private CostMap _map = null!;
    private (long, long, long, long) _seen;
    private long _cleanedAt;

    // The changes of the map since the start of this cache. A field remembers how many of them it knows.
    private readonly List<(long Tick, List<(int Cell, byte Before)> Cells)> _changes = [];
    private int _told;

    /// <summary>A loaded game must see the map from before the first order, else it takes the new wall for an old one.</summary>
    internal void Watch(World world) => Refresh(world);

    /// <summary>The cost of a cell. Flat grass costs 10, and a cost of 20 makes a walker twice as slow.</summary>
    public int Cost(World world, Cell cell)
    {
        Refresh(world);
        return _map[_map.Index(cell)];
    }

    /// <summary>
    /// A body can go from one cell to a cell beside it. The only way into a building and out of it is the door.
    /// </summary>
    public bool IsOpen(World world, Cell from, Cell to)
    {
        Refresh(world);
        return from == to || _map.LetsThrough(_map.Index(from), _map.Index(to));
    }

    public bool CanReach(World world, Cell from, Cell goal)
    {
        Refresh(world);
        var region = _map.Region(_map.Outside(_map.Index(from)));
        return region != 0 && region == _map.Region(_map.Index(goal));
    }

    /// <summary>The cost of the whole way, or <see cref="int.MaxValue"/> if there is none.</summary>
    public int Distance(World world, Cell from, Cell goal)
    {
        if (!CanReach(world, from, goal))
        {
            return FlowField.NoWay;
        }
        var start = _map.Outside(_map.Index(from));
        var cost = Known(world, goal).Cost(start);
        // The way can be so new that the field does not know it yet.
        return cost == FlowField.NoWay ? Fresh(world, goal).Cost(start) : cost;
    }

    /// <summary>
    /// Does a part of the search for a long way ahead of time. It changes no answer. Without it, the first step of a
    /// walk across the map takes a tick of 25 ms.
    /// </summary>
    internal void Prepare(World world, Cell from, Cell goal, int cells)
    {
        if (CanReach(world, from, goal))
        {
            Known(world, goal).Prepare(_map.Outside(_map.Index(from)), cells);
        }
    }

    /// <summary>
    /// The next cell on the best way. It is <paramref name="from"/> at the goal. Inside a building, it is the way out.
    /// </summary>
    public Cell Next(World world, Cell from, Cell goal)
    {
        Refresh(world);
        var start = _map.Index(from);
        var exit = _map.Exit(start);
        return _map.At(exit != start ? exit : Open(world, start, goal) ?? Fresh(world, goal).Next(start));
    }

    /// <summary>
    /// The next cell for this person. A person who meets a new wall takes a <see cref="Detour"/>. Else the old way
    /// calls the person back to the wall at the next step.
    /// </summary>
    internal Cell Next(World world, Entity person, Cell from, Cell goal)
    {
        Refresh(world);
        var start = _map.Index(from);
        if (_map.Exit(start) != start)
        {
            return _map.At(_map.Exit(start));
        }
        if (world.TryGet<Detour>(person, out var detour))
        {
            if (detour.Goal == goal && Beat(_map.Index(goal), world.Now) <= detour.Since)
            {
                return _map.At(Fresh(world, goal).Next(start));
            }
            world.Remove<Detour>(person);
        }
        if (Open(world, start, goal) is { } next)
        {
            return _map.At(next);
        }
        world.Set(person, new Detour(goal, world.Now));
        return _map.At(Fresh(world, goal).Next(start));
    }

    /// <summary>
    /// Writes the changes of this tick into the state, at its end. So a loaded game knows what each walker knows.
    /// </summary>
    internal void Tell(World world)
    {
        Refresh(world);
        foreach (var (entity, news) in world.All<WayNews>())
        {
            if (news.Tick < world.Now - NewsTicks)
            {
                world.Destroy(entity);
            }
        }
        // The first cost of each cell is the one from before the tick.
        var cells = _changes.Skip(_told).SelectMany(change => change.Cells).DistinctBy(cell => cell.Cell).ToArray();
        _told = _changes.Count;
        if (cells.Length > 0)
        {
            world.Set(world.Create(), new WayNews(world.Now, new(cells)));
        }
    }

    // The next cell on the known way, or null when the way does not exist or a new wall closes it.
    private int? Open(World world, int start, Cell goal)
    {
        var next = Known(world, goal).Next(start);
        return next == start ? (start == _map.Index(goal) ? start : null)
            : _map.IsOpen(start, next) ? next
            : null;
    }

    private FlowField Known(World world, Cell goal)
    {
        var index = _map.Index(goal);
        var beat = Beat(index, world.Now);
        if (!_fields.TryGetValue(index, out var field))
        {
            Forget(world.Now);
            _fields[index] = field = new(_map, index, beat) { Updates = Heard(beat) };
        }
        Repair(field, beat);
        field.UsedAt = world.Now;
        return field;
    }

    // To copy a field and to repair the copy is much cheaper than to look at the whole map again.
    private FlowField Fresh(World world, Cell goal)
    {
        var index = _map.Index(goal);
        if (!_fresh.TryGetValue(index, out var field))
        {
            _fresh[index] = field = Known(world, goal).Copy();
        }
        Repair(field, Now);
        field.UsedAt = world.Now;
        return field;
    }

    // Drops the fields that nobody used for some time.
    private void Forget(long now)
    {
        if (now - _cleanedAt < KeepTicks)
        {
            return;
        }
        _cleanedAt = now;
        foreach (var fields in (ReadOnlySpan<Dictionary<int, FlowField>>)[_fields, _fresh])
        {
            foreach (var (goal, field) in fields)
            {
                if (now - field.UsedAt > KeepTicks)
                {
                    fields.Remove(goal);
                }
            }
        }
    }

    private void Refresh(World world)
    {
        var now = (world.Revision<Building>(), world.Revision<Site>(), world.Revision<Field>(), world.Revision<Felling>());
        if (_world == world && _seen == now)
        {
            return;
        }
        var isNew = _world != world;
        if (isNew)
        {
            _fields.Clear();
            _fresh.Clear();
            _changes.Clear();
            _map = new(Placement.TheLand(world));
        }
        (_world, _seen, _cleanedAt) = (world, now, Math.Min(_cleanedAt, world.Now));
        var changed = _map.Update(world);
        if (isNew)
        {
            foreach (var (_, news) in world.All<WayNews>())
            {
                Add(news.Tick, [.. news.Costs.Cells]);
            }
            _told = _changes.Count;
        }
        else if (changed.Count > 0)
        {
            Add(world.Now, changed);
        }
    }

    private void Add(long tick, List<(int Cell, byte Before)> cells)
    {
        _changes.Add((tick, cells));
        foreach (var (cell, before) in cells)
        {
            _map.Remember(cell, tick, before);
        }
    }

    // The old way stays good for a moment after a change, and each goal hears of it at its own time. Without this, each
    // new wall and each finished cell of a road repaired every field in one tick. The time depends only on the goal and
    // the clock, so a loaded game has the same.
    private static long Beat(int goal, long now) => now - ((now + (goal * 7L)) % NewsTicks);

    // The number of changes from before the beat.
    private int Heard(long beat)
    {
        var heard = _changes.Count;
        while (heard > 0 && _changes[heard - 1].Tick >= beat)
        {
            heard--;
        }
        return heard;
    }

    // Only when somebody asks: most old fields are never used again.
    private void Repair(FlowField field, long before)
    {
        var heard = Heard(before);
        field.Before = before;
        if (field.Updates == heard)
        {
            return;
        }
        List<int> changed = [.. _changes.Take(field.Updates..heard).SelectMany(change => change.Cells).Select(cell => cell.Cell).Distinct()];
        field.Updates = heard;
        if (changed.Any(field.Knows))
        {
            field.Repair(changed);
        }
    }
}
