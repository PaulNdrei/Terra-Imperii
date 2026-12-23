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

    /// <summary>A new road reaches the plans of all walkers after this time, at most.</summary>
    private const int NewsTicks = 200;

    private readonly Dictionary<int, FlowField> _fields = [];
    private World? _world;
    private CostMap _map = null!;
    private (long, long, long, long) _seen;
    private long _cleanedAt;

    // The changed cells of each update. A field remembers how many updates it knows.
    private readonly List<List<int>> _changes = [];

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
        return from == to || _map.IsOpen(_map.Index(from), _map.Index(to));
    }

    public bool CanReach(World world, Cell from, Cell goal)
    {
        Refresh(world);
        var region = _map.Region(_map.Outside(_map.Index(from)));
        return region != 0 && region == _map.Region(_map.Index(goal));
    }

    /// <summary>The cost of the whole way, or <see cref="int.MaxValue"/> if there is none.</summary>
    public int Distance(World world, Cell from, Cell goal) =>
        CanReach(world, from, goal) ? Field(world, goal).Cost(_map.Outside(_map.Index(from))) : FlowField.NoWay;

    /// <summary>
    /// The next cell on the best way. It is <paramref name="from"/> at the goal. Inside a building, it is the way out.
    /// </summary>
    public Cell Next(World world, Cell from, Cell goal)
    {
        Refresh(world);
        var start = _map.Index(from);
        var exit = _map.Exit(start);
        return exit != start ? _map.At(exit) : _map.At(Field(world, goal).Next(start));
    }

    private FlowField Field(World world, Cell goal)
    {
        var index = _map.Index(goal);
        if (!_fields.TryGetValue(index, out var field))
        {
            Forget(world.Now);
            _fields[index] = field = new(_map, index) { Updates = _changes.Count, RoadsBefore = Beat(index, world.Now) };
        }
        Repair(field, Beat(index, world.Now));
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
        foreach (var (goal, field) in _fields)
        {
            if (now - field.UsedAt > KeepTicks)
            {
                _fields.Remove(goal);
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
        if (_world != world)
        {
            _fields.Clear();
            _changes.Clear();
            _map = new(Placement.TheLand(world));
        }
        (_world, _seen, _cleanedAt) = (world, now, Math.Min(_cleanedAt, world.Now));
        var changed = _map.Update(world);
        if (changed.Count > 0)
        {
            _changes.Add(changed);
        }
    }

    // A road only makes a way better, so the old way stays good for a moment. Each goal hears of the new roads at its own
    // time. Without this, each finished cell of a road repaired every field in one tick. The time depends only on the
    // goal and the clock, so a loaded game has the same.
    private static long Beat(int goal, long now) => now - ((now + (goal * 7L)) % NewsTicks);

    // Only when somebody asks: most old fields are never used again.
    private void Repair(FlowField field, long beat)
    {
        if (field.Updates == _changes.Count && field.RoadsBefore == beat)
        {
            return;
        }
        List<int> changed = [.. _changes.Skip(field.Updates).SelectMany(cells => cells), .. _map.PavedBetween(field.RoadsBefore, beat)];
        (field.Updates, field.RoadsBefore) = (_changes.Count, beat);
        if (changed.Any(field.Knows))
        {
            field.Repair(changed);
        }
    }
}
