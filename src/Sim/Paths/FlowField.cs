namespace Terra.Sim.Paths;

/// <summary>
/// The cost of the way from each cell to one goal (Dijkstra from the goal). Everybody who goes there shares it.
/// It grows only as far as the farthest walker who asked. A cell that is done has its exact cost, so the answer
/// does not depend on who asked first. That keeps two computers equal.
/// </summary>
internal sealed partial class FlowField
{
    public const int NoWay = int.MaxValue;
    private const int PageBits = 4;
    private const int PageSize = 1 << PageBits;
    private const int Buckets = 64; // More than the highest cost of one step.

    private readonly CostMap _map;
    private readonly int _goal;
    private readonly int _pagesAcross;

    // Small pages of the map: a field near a store must not pay for the whole land. A value is
    // the cost plus 1, or 0 for a cell that nobody saw.
    private readonly int[]?[] _pages;
    private readonly List<int>?[] _waiting = new List<int>?[Buckets];
    private int _count;
    private int _reached;

    public FlowField(CostMap map, int goal)
    {
        (_map, _goal) = (map, goal);
        _pagesAcross = (map.Width + PageSize - 1) >> PageBits;
        _pages = new int[]?[_pagesAcross * ((map.Height + PageSize - 1) >> PageBits)];
        Offer(goal, 0);
    }

    /// <summary>The tick of the last use.</summary>
    public long UsedAt { get; set; }

    /// <summary>This field knows the roads that were finished before this tick.</summary>
    public long RoadsBefore { get; set; }

    /// <summary>The number of changes of the map that this field knows.</summary>
    public int Updates { get; set; }

    public int Cost(int cell)
    {
        while (true)
        {
            var label = Label(cell);
            if (label > 0 && label - 1 < _reached)
            {
                return label - 1;
            }
            if (_count == 0)
            {
                return label > 0 ? label - 1 : NoWay;
            }
            Advance();
        }
    }

    /// <summary>The best next cell, or the cell itself at the goal or with no way.</summary>
    public int Next(int cell)
    {
        var cost = Cost(cell);
        if (cost is 0 or NoWay)
        {
            return cell;
        }
        var (best, next) = (int.MaxValue, cell);
        for (var direction = 0; direction < 8; direction++)
        {
            var side = _map.Neighbor(cell, direction);
            var label = side < 0 ? 0 : Label(side);
            if (label == 0)
            {
                continue;
            }
            var total = label - 1 + _map.Step(cell, side, direction, RoadsBefore);
            if (total < best)
            {
                (best, next) = (total, side);
            }
        }
        return next;
    }

    /// <summary>A change of the cell can change this field.</summary>
    public bool Knows(int cell)
    {
        if (Label(cell) > 0)
        {
            return true;
        }
        for (var direction = 0; direction < 8; direction++)
        {
            if (Label(_map.Beside(cell, direction)) > 0)
            {
                return true;
            }
        }
        return false;
    }

    // Finishes every cell with the cost _reached.
    private void Advance()
    {
        var bucket = _waiting[_reached % Buckets];
        if (bucket != null)
        {
            for (var i = 0; i < bucket.Count; i++)
            {
                var cell = bucket[i];
                _count--;
                if (Label(cell) - 1 != _reached)
                {
                    continue; // A cheaper way came later.
                }
                for (var direction = 0; direction < 8; direction++)
                {
                    var next = _map.Neighbor(cell, direction);
                    if (next >= 0)
                    {
                        Offer(next, _reached + _map.Step(cell, next, direction, RoadsBefore));
                    }
                }
            }
            bucket.Clear();
        }
        _reached++;
    }

    private void Offer(int cell, int cost)
    {
        ref var label = ref Place(cell);
        if (label == 0 || label - 1 > cost)
        {
            label = cost + 1;
            Wait(cell, cost);
        }
    }

    private void Wait(int cell, int cost)
    {
        (_waiting[cost % Buckets] ??= []).Add(cell);
        _count++;
    }

    private ref int Place(int cell)
    {
        var (c, r) = (cell % _map.Width, cell / _map.Width);
        var page = _pages[((r >> PageBits) * _pagesAcross) + (c >> PageBits)] ??= new int[PageSize * PageSize];
        return ref page[((r & (PageSize - 1)) << PageBits) + (c & (PageSize - 1))];
    }

    private int Label(int cell)
    {
        var (c, r) = (cell % _map.Width, cell / _map.Width);
        var page = _pages[((r >> PageBits) * _pagesAcross) + (c >> PageBits)];
        return page == null ? 0 : page[((r & (PageSize - 1)) << PageBits) + (c & (PageSize - 1))];
    }
}
