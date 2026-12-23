namespace Terra.Sim.Paths;

internal sealed partial class FlowField
{
    /// <summary>
    /// Makes the field right again after the cost of some cells changed. It touches only the cells whose best way
    /// went over them. A new field for each goal would stop the game for a moment at each new building.
    /// </summary>
    public void Repair(List<int> changed)
    {
        // A lost cell keeps its old value with a minus until the end of the first part, so nobody uses it.
        var open = new PriorityQueue<int, int>();
        List<int> lost = [];
        foreach (var cell in changed)
        {
            Lose(cell, lost);
        }
        foreach (var cell in changed)
        {
            LookAround(cell, open);
        }
        // In the order of the cost: when a cell is checked, all cells that can support it are already decided.
        while (open.TryDequeue(out var cell, out var cost))
        {
            if (Label(cell) > 0 && !HasSupport(cell, cost))
            {
                Lose(cell, lost);
                LookAround(cell, open);
            }
        }
        foreach (var cell in lost)
        {
            Place(cell) = 0;
        }
        foreach (var cell in lost)
        {
            if (_map.Cost(cell, Before) == 0)
            {
                continue;
            }
            if (cell == _goal)
            {
                Lower(cell, 0, open);
            }
            else
            {
                Seed(cell, open);
            }
        }
        // A cell that opens also opens the diagonal steps between the cells beside it.
        foreach (var cell in changed)
        {
            for (var direction = 0; direction < 8; direction++)
            {
                var side = _map.Beside(cell, direction);
                if (_map.Cost(side, Before) > 0)
                {
                    Seed(side, open);
                }
            }
        }
        while (open.TryDequeue(out var cell, out var cost))
        {
            if (Label(cell) - 1 != cost)
            {
                continue;
            }
            if (cost >= _reached)
            {
                Wait(cell, cost); // The search goes on from here when someone asks.
                continue;
            }
            for (var direction = 0; direction < 8; direction++)
            {
                var next = _map.Neighbor(cell, direction, Before);
                if (next >= 0)
                {
                    Lower(next, cost + _map.Step(cell, next, direction, Before), open);
                }
            }
        }
    }

    private void Lose(int cell, List<int> lost)
    {
        ref var label = ref Place(cell);
        label = -Math.Abs(label);
        lost.Add(cell);
    }

    // The known cells beside a lost one. The map can be closed there now, so it looks at all 8.
    private void LookAround(int cell, PriorityQueue<int, int> open)
    {
        for (var direction = 0; direction < 8; direction++)
        {
            var side = _map.Beside(cell, direction);
            var label = Label(side);
            if (label > 0)
            {
                open.Enqueue(side, label - 1);
            }
        }
    }

    private bool HasSupport(int cell, int cost)
    {
        if (cell == _goal)
        {
            return true;
        }
        for (var direction = 0; direction < 8; direction++)
        {
            var side = _map.Neighbor(cell, direction, Before);
            if (side >= 0 && Label(side) is > 0 and var label && label - 1 + _map.Step(cell, side, direction, Before) == cost)
            {
                return true;
            }
        }
        return false;
    }

    // The best cost from the finished cells around. A cell that was only seen cannot give a cost yet.
    private void Seed(int cell, PriorityQueue<int, int> open)
    {
        for (var direction = 0; direction < 8; direction++)
        {
            var side = _map.Neighbor(cell, direction, Before);
            if (side >= 0 && Label(side) is > 0 and var label && label - 1 < _reached)
            {
                Lower(cell, label - 1 + _map.Step(cell, side, direction, Before), open);
            }
        }
    }

    private void Lower(int cell, int cost, PriorityQueue<int, int> open)
    {
        ref var label = ref Place(cell);
        if (label == 0 || label - 1 > cost)
        {
            label = cost + 1;
            open.Enqueue(cell, cost);
        }
    }
}
