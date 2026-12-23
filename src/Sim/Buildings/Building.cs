using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Terrain;

namespace Terra.Sim.Buildings;

/// <summary>A building, ready or not. The entity also has a <see cref="Position"/>: the middle of the building.</summary>
/// <param name="Type">The row in <see cref="BuildingKinds"/>.</param>
/// <param name="Column">The most western column.</param>
/// <param name="Row">The most northern row.</param>
/// <param name="Turn">The side of the front: 0 south, 1 west, 2 north, 3 east.</param>
public sealed record Building(BuildingType Type, int Column, int Row, int Turn)
{
    /// <summary>The people who built it. It keeps their look and their size. <see cref="Culture.Plan"/> sets it.</summary>
    public Civilization Builders { get; init; }

    public BuildingKind Kind => BuildingKinds.Of(Type, Builders);

    public int Columns => Turn % 2 == 0 ? Kind.Width : Kind.Depth;

    public int Rows => Turn % 2 == 0 ? Kind.Depth : Kind.Width;

    /// <summary>The cell in front of the door. Everybody goes in and out here. A road is its own entrance.</summary>
    public Cell Entrance => Kind.Open ? new(Column, Row) : Turn switch
    {
        0 => new(Column + (Columns / 2), Row + Rows),
        1 => new(Column - 1, Row + (Rows / 2)),
        2 => new(Column + (Columns / 2), Row - 1),
        _ => new(Column + Columns, Row + (Rows / 2)),
    };

    /// <summary>The cell just inside the door.</summary>
    public Cell Door => Kind.Open ? Entrance : Turn switch
    {
        0 => new(Entrance.C, Entrance.R - 1),
        1 => new(Entrance.C + 1, Entrance.R),
        2 => new(Entrance.C, Entrance.R + 1),
        _ => new(Entrance.C - 1, Entrance.R),
    };

    public Position Middle =>
        new(((2 * Column) + Columns) * Land.CellSize / 2, ((2 * Row) + Rows) * Land.CellSize / 2);

    public bool Covers(Cell cell) =>
        cell.C >= Column && cell.R >= Row && cell.C < Column + Columns && cell.R < Row + Rows;

    // The text of the state hash. It names the builders only when they are not Roman, so a Roman city has the same hash as
    // before the other civilizations.
    public override string ToString() =>
        $"Building {{ Type = {Type}, Column = {Column}, Row = {Row}, Turn = {Turn}, Kind = {Kind}, Columns = {Columns}, Rows = {Rows}, "
        + $"Entrance = {Entrance}, Door = {Door}, Middle = {Middle}{(Builders == Civilization.Rome ? "" : $", Builders = {Builders}")} }}";

    public IEnumerable<Cell> Cells()
    {
        for (var r = Row; r < Row + Rows; r++)
        {
            for (var c = Column; c < Column + Columns; c++)
            {
                yield return new(c, r);
            }
        }
    }
}

/// <summary>
/// People take the building down. It is closed: no job, no work and no new goods. Its <c>WorkDone</c> counts the work.
/// </summary>
/// <param name="Since">The tick of the order.</param>
/// <param name="Next">The building that comes in its place, or null.</param>
public sealed record Demolition(long Since, Building? Next);

/// <summary>People must cut this tree, because a site or its field needs the ground. It is a component of the tree.</summary>
/// <param name="Site">The number of the entity of the site.</param>
public sealed record Felling(int Site);

/// <summary>The building is not ready. Its <c>Stock</c> has the goods that came, and its <c>WorkDone</c> the work.</summary>
public sealed record Site(long Since);
