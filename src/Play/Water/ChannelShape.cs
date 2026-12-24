using Terra.Sim.Terrain;
using Terra.Sim.Water;

namespace Terra.Play.Water;

/// <summary>The sides to which the ditch of a cell goes on. The shader of the ground reads the same numbers.</summary>
[Flags]
public enum Ways : byte
{
    None = 0,
    North = 1,
    East = 2,
    South = 4,
    West = 8,
}

/// <summary>What the ditch is like at one place, in metres.</summary>
/// <param name="Side">The distance to the middle line of the ditch.</param>
/// <param name="Level">The height of the water, or of the place for it.</param>
/// <param name="HasWater">Water flows here.</param>
/// <param name="FlowX">The way of the water to the east.</param>
/// <param name="FlowZ">The way of the water to the south.</param>
public readonly record struct ChannelPoint(double Side, double Level, bool HasWater, double FlowX, double FlowZ);

/// <summary>
/// The form of all ready canals. The rules know only cells. Here they become soft lines: a stair of cells is one straight
/// ditch, the water has the same height on both sides of each border, and the first cell opens into the river.
/// </summary>
public sealed class ChannelShape
{
    /// <summary>The ground of the land ends at this distance from the middle line, and the ditch begins.</summary>
    public const double Cut = 1.04;

    /// <summary>The edge of the bank, where the ditch lies on the ground again.</summary>
    public const double Edge = 1.5;

    /// <summary>From the water down to the bed.</summary>
    public const double Depth = 0.38;

    // In a deep ditch nobody sees the water. So the picture lifts it to this distance below the ground, so slowly that nobody
    // sees a slope: in metres for each cell. The rules do not know this.
    private const double Freeboard = 0.5;
    private const double Lift = 0.05;

    private const double Bed = 0.42;
    private const double Lip = 0.12;
    private const double Size = Land.CellSize / 1000.0;

    // A mouth ends where the river is deeper than the ditch.
    private const int LongestMouth = 5;

    private static readonly (Ways Way, int C, int R)[] Sides = [(Ways.North, 0, -1), (Ways.East, 1, 0), (Ways.South, 0, 1), (Ways.West, -1, 0)];

    private readonly Land? _land;
    private readonly Dictionary<Cell, Part> _parts = [];

    /// <param name="land">The land, or null for a picture of a ditch with no river.</param>
    /// <param name="channels">Each ready canal.</param>
    public ChannelShape(Land? land, IReadOnlyDictionary<Cell, Channel> channels)
    {
        _land = land;
        var levels = land is null ? channels.ToDictionary(item => item.Key, item => item.Value.Level / 1000.0) : Seen(land, channels);
        var order = land is null ? [] : Order(land, channels);
        foreach (var (cell, channel) in channels)
        {
            var ways = Sides.Where(side => channels.ContainsKey(Beside(cell, side))).Aggregate(Ways.None, (all, side) => all | side.Way);
            _parts[cell] = new(ways, levels[cell], channel.HasWater, order.GetValueOrDefault(cell, int.MaxValue / 2));
        }
        foreach (var cell in land is null ? [] : Mouths(land, channels))
        {
            Open(cell);
        }
    }

    /// <summary>Each cell with a ditch, also the ones of the mouths, and where it goes on.</summary>
    public IEnumerable<(Cell Cell, Ways Ways)> Cells => _parts.Select(part => (part.Key, part.Value.Ways));

    public bool Has(Cell cell) => _parts.ContainsKey(cell);

    public Ways WaysOf(Cell cell) => _parts.TryGetValue(cell, out var part) ? part.Ways : Ways.None;

    public double LevelOf(Cell cell) => _parts.TryGetValue(cell, out var part) ? part.Level : 0;

    /// <summary>The sides to which the water goes. A new mouth can turn it around with no change of its height.</summary>
    public Ways FlowOf(Cell cell) => !_parts.TryGetValue(cell, out var part) ? Ways.None
        : Sides.Where(side => _parts.TryGetValue(Beside(cell, side), out var next) && next.Order > part.Order).Aggregate(Ways.None, (all, side) => all | side.Way);

    /// <summary>The nearest part of the ditch, or null when none is near.</summary>
    public ChannelPoint? At(double x, double z)
    {
        ChannelPoint? best = null;
        var (column, row) = ((int)Math.Floor(x / Size), (int)Math.Floor(z / Size));
        for (var r = row - 1; r <= row + 1; r++)
        {
            for (var c = column - 1; c <= column + 1; c++)
            {
                if (_parts.TryGetValue(new(c, r), out var part))
                {
                    foreach (var line in Lines(new(c, r), part))
                    {
                        var point = line.At(x, z, part.HasWater);
                        best = best is { } old && old.Side <= point.Side ? old : point;
                    }
                }
            }
        }
        return best;
    }

    /// <summary>The height of the bed, of the wall or of the bank over the ground at this place.</summary>
    /// <param name="point">The ditch here.</param>
    /// <param name="ground">The height of the ground.</param>
    public static double HeightOf(ChannelPoint point, double ground)
    {
        // Under the water of the river there is no bank.
        var lip = Lip * Soft(-0.05, 0.25, ground - point.Level);
        var bed = point.Level - Depth;
        var height = point.Side < 1
            ? bed + ((ground + lip - bed) * Soft(Bed, 1, point.Side))
            : ground + lip - ((lip + 0.08) * Soft(1.12, Edge, point.Side));
        return ground < point.Level ? Math.Min(height, ground) : height;
    }

    /// <summary>The ground of a person, or null outside a ditch.</summary>
    public double? FloorAt(double x, double z, double ground) =>
        At(x, z) is { Side: < Edge } point ? HeightOf(point, ground) : null;

    private static Cell Beside(Cell cell, (Ways Way, int C, int R) side) => new(cell.C + side.C, cell.R + side.R);

    private static Ways Back(Ways way) => way switch { Ways.North => Ways.South, Ways.East => Ways.West, Ways.South => Ways.North, _ => Ways.East };

    private static double Soft(double low, double high, double value)
    {
        var t = Math.Clamp((value - low) / (high - low), 0, 1);
        return t * t * (3 - (2 * t));
    }

    private static Dictionary<Cell, double> Seen(Land land, IReadOnlyDictionary<Cell, Channel> channels)
    {
        var levels = new Dictionary<Cell, double>();
        var next = new PriorityQueue<Cell, double>();
        foreach (var (cell, channel) in channels)
        {
            var low = Enumerable.Range(0, 4).Min(i => land.CornerHeight(cell.C + (i % 2), cell.R + (i / 2))) / 1000.0;
            var level = channel.Level / 1000.0;
            next.Enqueue(cell, Canals.RiverBeside(land, cell) is null ? Math.Max(level, low - Freeboard) : level);
        }
        // The lowest water comes first, and each neighbor is only a little higher.
        while (next.TryDequeue(out var cell, out var level))
        {
            if (levels.TryAdd(cell, Math.Max(level, channels[cell].Level / 1000.0)))
            {
                foreach (var side in Sides.Where(side => channels.ContainsKey(Beside(cell, side)) && !levels.ContainsKey(Beside(cell, side))))
                {
                    next.Enqueue(Beside(cell, side), levels[cell] + Lift);
                }
            }
        }
        return levels;
    }

    // The number of cells from the river. The water goes from a low number to a high one.
    private static Dictionary<Cell, int> Order(Land land, IReadOnlyDictionary<Cell, Channel> channels)
    {
        var order = new Dictionary<Cell, int>();
        var next = new Queue<Cell>();
        foreach (var cell in channels.Keys.Where(cell => channels[cell].HasWater && Canals.RiverBeside(land, cell) is not null))
        {
            order[cell] = 0;
            next.Enqueue(cell);
        }
        while (next.TryDequeue(out var cell))
        {
            foreach (var side in Sides)
            {
                if (channels.ContainsKey(Beside(cell, side)) && order.TryAdd(Beside(cell, side), order[cell] + 1))
                {
                    next.Enqueue(Beside(cell, side));
                }
            }
        }
        return order;
    }

    // An end of a canal beside the river. A canal that runs along the river opens once, also when no end is there.
    private static List<Cell> Mouths(Land land, IReadOnlyDictionary<Cell, Channel> channels)
    {
        List<Cell> mouths = [];
        var seen = new HashSet<Cell>();
        foreach (var start in channels.Keys.Where(seen.Add))
        {
            List<Cell> all = [start];
            for (var i = 0; i < all.Count; i++)
            {
                all.AddRange(Sides.Select(side => Beside(all[i], side)).Where(cell => channels.ContainsKey(cell) && seen.Add(cell)));
            }
            var banks = all.Where(cell => channels[cell].HasWater && Canals.RiverBeside(land, cell) is not null).ToList();
            var ends = banks.Where(cell => Sides.Count(side => channels.ContainsKey(Beside(cell, side))) <= 1).ToList();
            mouths.AddRange(ends.Count > 0 ? ends : banks.Take(1));
        }
        return mouths;
    }

    private void Open(Cell cell)
    {
        var part = _parts[cell];
        // Straight on is the best way into the river.
        var side = Sides.Where(side => !_parts.ContainsKey(Beside(cell, side)) && RiverIn(Beside(cell, side)) is not null)
            .OrderByDescending(side => part.Ways == Back(side.Way)).FirstOrDefault();
        if (side.Way == Ways.None)
        {
            return;
        }
        _parts[cell] = part with { Ways = part.Ways | side.Way };
        var at = cell;
        for (var i = 1; i <= LongestMouth; i++)
        {
            at = Beside(at, side);
            if (_parts.ContainsKey(at) || RiverIn(at) is not { } river)
            {
                return;
            }
            _parts[at] = new(side.Way | Back(side.Way), river.Level, true, -i);
            if (river.Depth > Depth - 0.15)
            {
                return;
            }
        }
    }

    // The river in a cell with at least one wet corner: its height, and how much water is over the highest corner.
    private (double Level, double Depth)? RiverIn(Cell cell)
    {
        var (level, high) = (int.MinValue, int.MinValue);
        if (_land is null)
        {
            return null;
        }
        for (var i = 0; i < 4; i++)
        {
            var (c, r) = (cell.C + (i % 2), cell.R + (i / 2));
            var height = _land.CornerHeight(c, r);
            high = Math.Max(high, height);
            if (_land.CornerWater(c, r) > height && _land.GroundAt(c * Land.CellSize, r * Land.CellSize) == Ground.River)
            {
                level = Math.Max(level, _land.CornerWater(c, r));
            }
        }
        return level == int.MinValue ? null : (level / 1000.0, (level - high) / 1000.0);
    }

    private IEnumerable<Line> Lines(Cell cell, Part part)
    {
        var middle = new End((cell.C + 0.5) * Size, (cell.R + 0.5) * Size, part.Level, part.Order);
        End EdgeOf((Ways Way, int C, int R) side)
        {
            var next = _parts.TryGetValue(Beside(cell, side), out var other) ? other : part;
            return new(
                middle.X + (side.C * Size / 2),
                middle.Z + (side.R * Size / 2),
                // The river stays flat, so the water goes down only behind the mouth.
                next.Order < 0 ? next.Level : part.Order < 0 ? part.Level : (part.Level + next.Level) / 2,
                (part.Order + next.Order) / 2.0);
        }
        var ends = Sides.Where(side => part.Ways.HasFlag(side.Way)).Select(EdgeOf).ToArray();
        // Two ends make one line. So a stair of cells becomes a straight ditch.
        return ends.Length switch
        {
            0 => [new(middle, middle)],
            2 => [new(ends[0], ends[1])],
            _ => ends.Select(end => new Line(middle, end)),
        };
    }

    private readonly record struct Part(Ways Ways, double Level, bool HasWater, int Order);

    private readonly record struct End(double X, double Z, double Level, double Order);

    private readonly record struct Line(End From, End To)
    {
        public ChannelPoint At(double x, double z, bool hasWater)
        {
            var (dx, dz) = (To.X - From.X, To.Z - From.Z);
            var length = Math.Sqrt((dx * dx) + (dz * dz));
            var share = length == 0 ? 0 : Math.Clamp((((x - From.X) * dx) + ((z - From.Z) * dz)) / (length * length), 0, 1);
            var side = Math.Sqrt(Math.Pow(x - From.X - (dx * share), 2) + Math.Pow(z - From.Z - (dz * share), 2));
            var way = length == 0 ? 0 : Math.Sign(To.Order - From.Order) / length;
            return new(side, From.Level + ((To.Level - From.Level) * share), hasWater, dx * way, dz * way);
        }
    }
}
