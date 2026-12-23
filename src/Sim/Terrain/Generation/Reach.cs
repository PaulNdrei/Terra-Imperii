namespace Terra.Sim.Terrain.Generation;

/// <summary>Where a walker from the start can come, so that nothing to collect stands out of reach.</summary>
internal sealed class Reach
{
    private readonly Land _land;
    private readonly bool[,] _reached;

    public Reach(Land land)
    {
        _land = land;
        _reached = new bool[land.Columns, land.Rows];
        var open = new Stack<(int C, int R)>();
        void Visit(int c, int r)
        {
            if (land.StepCost(c, r) > 0 && !_reached[c, r])
            {
                _reached[c, r] = true;
                open.Push((c, r));
            }
        }
        Visit(land.Start.X / Land.CellSize, land.Start.Z / Land.CellSize);
        while (open.TryPop(out var at))
        {
            Visit(at.C + 1, at.R);
            Visit(at.C - 1, at.R);
            Visit(at.C, at.R + 1);
            Visit(at.C, at.R - 1);
        }
    }

    /// <summary>A walker can come to the cell itself.</summary>
    public bool At(int c, int r) => _reached[c, r];

    /// <summary>A walker can come to the cell of the place, or to one of the eight cells around it.</summary>
    public bool Beside(int x, int z)
    {
        var (c, r) = (x / Land.CellSize, z / Land.CellSize);
        for (var i = 0; i < 9; i++)
        {
            var (column, row) = (c + (i % 3) - 1, r + (i / 3) - 1);
            if (column >= 0 && row >= 0 && column < _land.Columns && row < _land.Rows && _reached[column, row])
            {
                return true;
            }
        }
        return false;
    }
}
