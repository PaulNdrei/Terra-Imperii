using System.Collections;
using Terra.Sim.Terrain;

namespace Terra.Sim.Water;

/// <summary>Cells with a mark, in the order in which they came. So each computer reads them in the same order.</summary>
public sealed class CellMarks(IEnumerable<Cell> cells) : IEnumerable<Cell>
{
    private readonly Dictionary<Cell, bool> _cells = cells.Distinct().ToDictionary(cell => cell, _ => true);

    public bool Has(Cell cell) => _cells.ContainsKey(cell);

    /// <summary>It is false when the cell already had a mark.</summary>
    internal bool Add(Cell cell) => _cells.TryAdd(cell, true);

    internal void Add(IEnumerable<Cell> cells)
    {
        foreach (var cell in cells)
        {
            Add(cell);
        }
    }

    public IEnumerator<Cell> GetEnumerator() => _cells.Keys.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
