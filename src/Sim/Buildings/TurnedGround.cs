using System.Runtime.CompilerServices;
using Terra.Sim.Core;
using Terra.Sim.Terrain;

namespace Terra.Sim.Buildings;

/// <summary>
/// The cells of a building that stands aslant. They come only from the building, and many rules ask for them, so each
/// building finds them once.
/// </summary>
internal sealed class TurnedGround
{
    /// <summary>
    /// A cell is closed when its middle is so near to a wall, in millimetres. With this number, no straight step between two
    /// open cells goes through a corner. At a right angle the next middle is a metre away, so a wall there closes no more.
    /// </summary>
    internal const int Edge = 700;

    // The opening keeps this far from the two ends of the front.
    private const int Post = 600;

    // A step aslant goes nearer to the posts, so a straight one is better when it is a little farther from the middle.
    private const int Aslant = 400;

    private static readonly ConditionalWeakTable<Building, TurnedGround> Known = [];

    private readonly bool[] _closed;

    private TurnedGround(Building building)
    {
        var kind = building.Kind;
        Walls = new(building.Middle, building.Degrees, kind.Width * Land.CellSize, kind.Depth * Land.CellSize);
        var reach = ((kind.Width + kind.Depth) / 2) + 2;
        var middle = Cell.Of(building.Middle);
        List<Cell> cells = [];
        List<Cell> rooms = [];
        for (var i = 0; i < ((2 * reach) + 1) * ((2 * reach) + 1); i++)
        {
            var cell = new Cell(middle.C + (i % ((2 * reach) + 1)) - reach, middle.R + (i / ((2 * reach) + 1)) - reach);
            if (Walls.Holds(cell.Center))
            {
                rooms.Add(cell);
            }
            if (Walls.Far(cell.Center) < Edge)
            {
                cells.Add(cell);
            }
        }
        (Cells, Rooms) = ([.. cells], [.. rooms]);
        var (west, north) = (cells.Min(cell => cell.C), cells.Min(cell => cell.R));
        Bounds = new(west, north, cells.Max(cell => cell.C) - west + 1, cells.Max(cell => cell.R) - north + 1);
        _closed = new bool[Bounds.Columns * Bounds.Rows];
        foreach (var cell in cells)
        {
            _closed[((cell.R - north) * Bounds.Columns) + cell.C - west] = true;
        }
        (Door, Entrance) = FindDoor();
    }

    public WallBox Walls { get; }

    /// <summary>Each cell that nobody can walk on, from north to south.</summary>
    public Cell[] Cells { get; }

    /// <summary>The cells with their middle between the walls.</summary>
    public Cell[] Rooms { get; }

    public CellBox Bounds { get; }

    public Cell Door { get; }

    public Cell Entrance { get; }

    public static TurnedGround Of(Building building) => Known.GetValue(building, building => new(building));

    public bool Covers(Cell cell) => Bounds.Has(cell) && _closed[((cell.R - Bounds.Row) * Bounds.Columns) + cell.C - Bounds.Column];

    // The step through the front that is nearest to its middle, from an open cell to a cell inside.
    private (Cell Door, Cell Entrance) FindDoor()
    {
        var best = (Rooms[0], Rooms[0]);
        var least = long.MaxValue;
        foreach (var door in Rooms)
        {
            var (aside, ahead) = Walls.Into(door.Center);
            for (var i = 0; i < 9; i++)
            {
                var outside = new Cell(door.C + (i % 3) - 1, door.R + (i / 3) - 1);
                var (nextAside, nextAhead) = Walls.Into(outside.Center);
                if (nextAhead < Walls.HalfDeep || Covers(outside))
                {
                    continue;
                }
                var through = Math.Abs(aside + ((nextAside - aside) * (Walls.HalfDeep - ahead) / (nextAhead - ahead)));
                var bad = through + (i % 2 == 0 ? Aslant : 0) + (Math.Abs(nextAside) / 4) + (through > Walls.HalfWide - Post ? 100_000 : 0);
                if (bad < least)
                {
                    (least, best) = (bad, (door, outside));
                }
            }
        }
        return best;
    }
}

/// <summary>A rectangle of cells.</summary>
/// <param name="Column">The most western column.</param>
/// <param name="Row">The most northern row.</param>
/// <param name="Columns">From west to east.</param>
/// <param name="Rows">From north to south.</param>
public readonly record struct CellBox(int Column, int Row, int Columns, int Rows)
{
    public bool Has(Cell cell) => cell.C >= Column && cell.R >= Row && cell.C < Column + Columns && cell.R < Row + Rows;

    /// <summary>One free line of cells is between the two.</summary>
    public bool HasLane(CellBox other) =>
        Column > other.Column + other.Columns || other.Column > Column + Columns || Row > other.Row + other.Rows || other.Row > Row + Rows;
}
