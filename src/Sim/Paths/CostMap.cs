using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Farming;
using Terra.Sim.Lives;
using Terra.Sim.Terrain;

namespace Terra.Sim.Paths;

/// <summary>The cost to walk over each cell: 0 is closed, 10 is flat grass, 6 is a road.</summary>
internal sealed class CostMap
{
    public const int Flat = 10;
    public const int Highest = 40;
    private const int Road = 6;
    private const int Crop = 16;
    private const int Ford = 26;

    /// <summary>Down into the water of a canal and up again. A road over it is a bridge.</summary>
    private const int Ditch = 30;

    // A closed ring around the map, so that no step needs to look for the edge.
    private const int Ring = 1;

    private readonly byte[] _land;
    private readonly int[] _steps;
    private byte[] _cost;
    private readonly Dictionary<int, int> _exits = [];
    private byte[] _next;

    // For each cell, the tick of the last change, and the costs before each change. A field that is older than a change
    // uses the cost from before it.
    private readonly long[] _changedAt;
    private readonly Dictionary<int, List<(long Tick, byte Before)>> _past = [];

    public CostMap(Land land)
    {
        (Width, Height) = (land.Columns + (2 * Ring), land.Rows + (2 * Ring));
        _steps = [Width, -1, -Width, 1, Width + 1, Width - 1, -Width - 1, -Width + 1];
        _land = new byte[Width * Height];
        for (var r = 0; r < land.Rows; r++)
        {
            for (var c = 0; c < land.Columns; c++)
            {
                _land[Index(new(c, r))] = LandCost(land, c, r);
            }
        }
        (_cost, _next) = ([.. _land], new byte[_land.Length]);
        _changedAt = new long[_land.Length];
        Array.Fill(_changedAt, long.MinValue);
    }

    /// <summary>The cells from west to east, with the ring.</summary>
    public int Width { get; }

    public int Height { get; }

    public int this[int cell] => _cost[cell];

    public int Index(Cell cell) => ((cell.R + Ring) * Width) + cell.C + Ring;

    public Cell At(int index) => new((index % Width) - Ring, (index / Width) - Ring);

    // In a building, the next cell on the way out: first the door, then the entrance. Else the cell itself.
    private int Exit(int cell) => _exits.GetValueOrDefault(cell, cell);

    /// <summary>
    /// The next cell for somebody on closed ground: the way out of a building, or an open cell beside a new grave. Else
    /// the cell itself.
    /// </summary>
    public int WayOut(int cell)
    {
        if (_cost[cell] > 0 || Exit(cell) != cell)
        {
            return Exit(cell);
        }
        foreach (var step in _steps)
        {
            // The ring around the map is closed, and nobody stands on it.
            if (cell + step is >= 0 and var next && next < _cost.Length && _cost[next] > 0)
            {
                return next;
            }
        }
        return cell;
    }

    /// <summary>From one cell to a cell beside it. A person on closed ground can always leave it.</summary>
    public bool LetsThrough(int from, int to)
    {
        var (exit, entry) = (Exit(from), Exit(to));
        return (exit != from, entry != to) switch
        {
            (false, false) => _cost[to] > 0 || _cost[from] == 0,
            (true, true) => DoorOf(from) == DoorOf(to),
            (false, true) => entry == from,
            (true, false) => exit == to,
        };
    }

    // The exit of the door is outside, and the exit of each other cell of the building is the door.
    private int DoorOf(int cell) => Exit(cell) is var exit && Exit(exit) != exit ? exit : cell;

    /// <summary>The cell itself, or the first open one on the way out: the entrance of a building, or a cell beside a grave.</summary>
    public int Outside(int cell)
    {
        // From a room to the door, to the entrance, and away from there when it is closed.
        for (var i = 0; i < 3 && WayOut(cell) is var next && next != cell; i++)
        {
            cell = next;
        }
        return cell;
    }

    /// <summary>The cost for someone who knows only the changes from before the tick.</summary>
    public int Cost(int cell, long before)
    {
        if (_changedAt[cell] < before)
        {
            return _cost[cell];
        }
        foreach (var (tick, cost) in _past[cell])
        {
            if (tick >= before)
            {
                return cost;
            }
        }
        return _cost[cell];
    }

    /// <summary>The map had another cost in this cell until the tick.</summary>
    public void Remember(int cell, long tick, byte before)
    {
        if (!_past.TryGetValue(cell, out var past))
        {
            _past[cell] = past = [];
        }
        // No field asks for so old a cost.
        past.RemoveAll(change => change.Tick < tick - Ways.NewsTicks);
        past.Add((tick, before));
        _changedAt[cell] = tick;
    }

    /// <summary>Reads all buildings and fields again. It gives the cells whose cost is different now.</summary>
    public List<OldCost> Update(World world)
    {
        var next = _next;
        _land.CopyTo(next, 0);
        _exits.Clear();
        foreach (var (entity, building) in world.All<Building>())
        {
            if (world.TryGet<Field>(entity, out var field))
            {
                foreach (var cell in field.Cells)
                {
                    next[Index(cell)] = Crop;
                }
            }
            if (building.Kind.Open)
            {
                var road = Index(building.Entrance);
                next[road] = world.Has<Site>(entity) ? next[road]
                    : building.Type == BuildingType.Road ? (byte)Road
                    : next[road] == Road ? next[road]
                    : (byte)Math.Max(next[road], (byte)Ditch);
                continue;
            }
            if (!Construction.IsClear(world, entity))
            {
                continue;
            }
            foreach (var cell in building.Cells())
            {
                next[Index(cell)] = 0;
                _exits[Index(cell)] = Index(cell == building.Door ? building.Entrance : building.Door);
            }
        }
        foreach (var (entity, _) in world.All<Grave>())
        {
            // Nobody walks through the stone, and people can still leave a building that stood there first.
            if (world.TryGet<Position>(entity, out var at) && !_exits.ContainsKey(Index(Cell.Of(at))))
            {
                next[Index(Cell.Of(at))] = 0;
            }
        }
        List<OldCost> changed = [];
        for (var i = 0; i < next.Length; i++)
        {
            i += next.AsSpan(i).CommonPrefixLength(_cost.AsSpan(i));
            if (i < next.Length)
            {
                changed.Add(new(i, _cost[i]));
            }
        }
        (_cost, _next) = (next, _cost);
        return changed;
    }

    /// <summary>The cost of a straight way over flat grass.</summary>
    public int Straight(int from, int to)
    {
        var (c, r) = (Math.Abs((from % Width) - (to % Width)), Math.Abs((from / Width) - (to / Width)));
        return (10 * Math.Max(c, r)) + (4 * Math.Min(c, r));
    }

    /// <summary>
    /// The next cell in one of 8 directions, or -1. A diagonal step needs both cells beside it open. The tick says
    /// which changes the walker knows.
    /// </summary>
    public int Neighbor(int cell, int direction, long before)
    {
        var next = cell + _steps[direction];
        if (Cost(next, before) == 0)
        {
            return -1;
        }
        if (direction > 3)
        {
            // The two straight steps that make this diagonal one.
            var down = direction < 6 ? Width : -Width;
            if (Cost(cell + down, before) == 0 || Cost(next - down, before) == 0)
            {
                return -1;
            }
        }
        return next;
    }

    /// <summary>The cell in one of 8 directions, open or not. The start must not be in the ring.</summary>
    public int Beside(int cell, int direction) => cell + _steps[direction];

    /// <summary>
    /// The cost of one step for someone who knows the changes from before the tick. It is the same in both directions.
    /// </summary>
    public int Step(int from, int to, int direction, long before) =>
        (Cost(from, before) + Cost(to, before)) * (direction > 3 ? 7 : 5) / 10;

    /// <summary>Everybody can make this step now. The cells touch each other.</summary>
    public bool IsOpen(int from, int to)
    {
        for (var direction = 0; direction < 8; direction++)
        {
            if (from + _steps[direction] == to)
            {
                return Neighbor(from, direction, long.MaxValue) == to;
            }
        }
        return false;
    }

    private static byte LandCost(Land land, int c, int r)
    {
        if (land.StepCost(c, r) == 0)
        {
            return 0;
        }
        var low = int.MaxValue;
        var high = int.MinValue;
        var wet = false;
        for (var i = 0; i < 4; i++)
        {
            var (column, row) = (c + (i % 2), r + (i / 2));
            var height = land.CornerHeight(column, row);
            var water = land.CornerWater(column, row);
            low = Math.Min(low, height);
            high = Math.Max(high, height);
            wet |= water != Land.NoWater && water > height;
        }
        // Each 10% of slope makes the walk one tenth slower.
        return (byte)Math.Min(Highest, (wet ? Ford : Flat) + ((high - low) * 10 / Land.CellSize));
    }
}
