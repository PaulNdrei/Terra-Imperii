using Terra.Sim.Terrain;

namespace Terra.Sim.Paths;

/// <summary>
/// The map from far away. Each connected part of a small square is one node, and its cheapest cell has its name. A
/// search over the nodes looks at some thousand of them, and a search over the cells at more than 100,000. Everything
/// here depends only on the map of now, so a loaded game has the same.
/// </summary>
internal sealed class Blocks
{
    private const int Size = 8;

    private readonly CostMap _map;
    private readonly int _across;

    // The node of each cell, or 0 for a closed one. The ring around the map is closed, so no node has the name 0.
    private readonly int[] _nodes;
    private readonly List<int>[] _inBlock;
    private readonly Dictionary<int, (int Node, int Cost)[]> _links = [];
    private readonly Dictionary<int, Dictionary<int, int>> _costs = [];
    private readonly Dictionary<int, PriorityQueue<int, int>> _open = [];

    // Each change of the map ends all searches. New ones for each goal were a large part of all new memory in a grown city.
    private readonly Stack<(Dictionary<int, int> Costs, PriorityQueue<int, int> Open)> _spare = new();

    // One place for each cell, but only the nodes use theirs. A dictionary here took 11 ms after a new building.
    private readonly int[] _regions;
    private readonly Stack<int> _next = new();
    private bool _knowsRegions;

    public Blocks(CostMap map)
    {
        _map = map;
        _across = (map.Width + Size - 1) / Size;
        (_nodes, _regions) = (new int[map.Width * map.Height], new int[map.Width * map.Height]);
        _inBlock = [.. Enumerable.Range(0, _across * ((map.Height + Size - 1) / Size)).Select(_ => new List<int>())];
        for (var block = 0; block < _inBlock.Length; block++)
        {
            Read(block);
        }
    }

    public int Node(int cell) => _nodes[cell];

    /// <summary>Two cells with the same number have a path between them. A closed cell has the number 0.</summary>
    public int Region(int cell)
    {
        if (!_knowsRegions)
        {
            FindRegions();
        }
        return _regions[_nodes[cell]];
    }

    /// <summary>These cells have another cost now.</summary>
    public void Update(List<OldCost> changed)
    {
        foreach (var (goal, costs) in _costs)
        {
            costs.Clear();
            _open[goal].Clear();
            _spare.Push((costs, _open[goal]));
        }
        _costs.Clear();
        _open.Clear();
        foreach (var block in changed.Select(change => BlockOf(change.Cell)).Distinct())
        {
            // The cells at the side of the next block have links to this one.
            for (var i = 0; i < 9; i++)
            {
                var near = block + ((i / 3) - 1) * _across + (i % 3) - 1;
                if (near >= 0 && near < _inBlock.Length)
                {
                    _inBlock[near].ForEach(node => _links.Remove(node));
                }
            }
            Read(block);
        }
        // Only a cell that opens or closes can part the land, but the names of the nodes can change with each cost.
        _knowsRegions = false;
    }

    /// <summary>About the cost of the way between two nodes, or <see cref="FlowField.NoWay"/>.</summary>
    public int Cost(int node, int goal)
    {
        if (!_costs.TryGetValue(goal, out var costs))
        {
            (_costs[goal], _open[goal]) = _spare.TryPop(out var old) ? old : (new(), new());
            costs = _costs[goal];
            costs[goal] = 0;
            _open[goal].Enqueue(goal, 0);
        }
        // The queue still holds the node when its cost is not the final one.
        var open = _open[goal];
        while (open.TryPeek(out _, out var least) && !(costs.TryGetValue(node, out var known) && known <= least))
        {
            open.TryDequeue(out var next, out var cost);
            if (costs[next] < cost)
            {
                continue;
            }
            foreach (var (side, step) in Links(next))
            {
                if (!costs.TryGetValue(side, out var before) || before > cost + step)
                {
                    costs[side] = cost + step;
                    open.Enqueue(side, cost + step);
                }
            }
        }
        return costs.GetValueOrDefault(node, FlowField.NoWay);
    }

    /// <summary>
    /// The first node on the way whose cost to the goal is under the limit. Many walkers to one goal meet at the same
    /// nodes, so they share their searches.
    /// </summary>
    public int Ahead(int node, int goal, int limit)
    {
        while (node != goal && Cost(node, goal) > limit)
        {
            var (best, least) = (goal, int.MaxValue);
            foreach (var (side, step) in Links(node))
            {
                var cost = Cost(side, goal);
                if (cost != FlowField.NoWay && (cost + step < least || (cost + step == least && side < best)))
                {
                    (best, least) = (side, cost + step);
                }
            }
            node = best;
        }
        return node;
    }

    private int BlockOf(int cell) => (cell / _map.Width / Size * _across) + (cell % _map.Width / Size);

    // Finds the connected parts of one square.
    private void Read(int block)
    {
        var (left, top) = (block % _across * Size, block / _across * Size);
        var (right, bottom) = (Math.Min(left + Size, _map.Width), Math.Min(top + Size, _map.Height));
        for (var r = top; r < bottom; r++)
        {
            Array.Clear(_nodes, (r * _map.Width) + left, right - left);
        }
        _inBlock[block].Clear();
        var middle = (((top + bottom) / 2) * _map.Width) + ((left + right) / 2);
        List<int> part = [];
        for (var r = top; r < bottom; r++)
        {
            for (var c = left; c < right; c++)
            {
                var start = (r * _map.Width) + c;
                if (_map[start] == 0 || _nodes[start] != 0)
                {
                    continue;
                }
                part.Clear();
                part.Add(start);
                _nodes[start] = start;
                for (var i = 0; i < part.Count; i++)
                {
                    // The four straight sides are enough: a diagonal step needs them open.
                    for (var direction = 0; direction < 4; direction++)
                    {
                        var next = _map.Neighbor(part[i], direction, long.MaxValue);
                        if (next >= 0 && _nodes[next] != start && BlockOf(next) == block)
                        {
                            _nodes[next] = start;
                            part.Add(next);
                        }
                    }
                }
                // A road cell is the cheapest one, so long ways go along the roads.
                var name = part.MinBy(cell => (_map[cell], _map.Straight(cell, middle), cell));
                part.ForEach(cell => _nodes[cell] = name);
                _inBlock[block].Add(name);
            }
        }
    }

    // The search asks this for each node. The slow part is a method of its own, because its lambda costs an object at
    // each call, also when the answer is known.
    private (int Node, int Cost)[] Links(int node) => _links.TryGetValue(node, out var links) ? links : FindLinks(node);

    private (int Node, int Cost)[] FindLinks(int node)
    {
        var block = BlockOf(node);
        var (left, top) = (block % _across * Size, block / _across * Size);
        SortedSet<int> sides = [];
        for (var i = 0; i < Size * Size; i++)
        {
            var (c, r) = (left + (i % Size), top + (i / Size));
            var cell = (r * _map.Width) + c;
            if (c >= _map.Width || r >= _map.Height || _nodes[cell] != node)
            {
                continue;
            }
            for (var direction = 0; direction < 8; direction++)
            {
                var side = _map.Neighbor(cell, direction, long.MaxValue);
                if (side >= 0 && _nodes[side] != node)
                {
                    sides.Add(_nodes[side]);
                }
            }
        }
        return _links[node] = [.. sides.Select(side => (side, Math.Max(1, _map.Straight(node, side) * (_map[node] + _map[side]) / 20)))];
    }

    private void FindRegions()
    {
        _knowsRegions = true;
        Array.Clear(_regions);
        foreach (var nodes in _inBlock)
        {
            foreach (var start in nodes)
            {
                if (_regions[start] != 0)
                {
                    continue;
                }
                _regions[start] = start;
                _next.Push(start);
                while (_next.TryPop(out var node))
                {
                    foreach (var (side, _) in Links(node))
                    {
                        if (_regions[side] == 0)
                        {
                            _regions[side] = start;
                            _next.Push(side);
                        }
                    }
                }
            }
        }
    }
}
