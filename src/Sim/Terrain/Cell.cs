using System.Collections;
using Terra.Sim.Core;

namespace Terra.Sim.Terrain;

/// <summary>One square of the land. Paths, buildings and fields use whole cells.</summary>
public readonly record struct Cell(int C, int R)
{
    public Position Center => new((C * Land.CellSize) + (Land.CellSize / 2), (R * Land.CellSize) + (Land.CellSize / 2));

    public static Cell Of(Position at) => new(at.X / Land.CellSize, at.Z / Land.CellSize);

    public override string ToString() => $"{C},{R}";
}

/// <summary>Cells that never change. Two lists with the same cells are equal, and the text shows each cell.</summary>
public sealed class CellList(IEnumerable<Cell> cells) : IReadOnlyList<Cell>, IEquatable<CellList>
{
    private readonly Cell[] _cells = [.. cells];

    public int Count => _cells.Length;

    public Cell this[int index] => _cells[index];

    public bool Equals(CellList? other) => other != null && _cells.AsSpan().SequenceEqual(other._cells);

    public override bool Equals(object? obj) => Equals(obj as CellList);

    // A list is a poor key: the first cell is enough.
    public override int GetHashCode() => _cells.Length == 0 ? 0 : (_cells[0].C * 4096) + _cells[0].R;

    public override string ToString() => string.Join(' ', _cells);

    public IEnumerator<Cell> GetEnumerator() => ((IEnumerable<Cell>)_cells).GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
