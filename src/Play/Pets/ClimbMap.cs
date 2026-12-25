using System.Numerics;

namespace Terra.Play.Pets;

/// <summary>A flat place on a wall or a roof where a cat can lie, and the way up to it.</summary>
/// <param name="Start">The place on the ground where the way begins.</param>
/// <param name="Up">The way from there. The last point is the place itself.</param>
/// <param name="Side">The way along the wall, 1 long. The cat lies along it.</param>
/// <param name="Building">The number of the building, or 0 for a place on a model.</param>
public sealed record Perch(Spot Start, IReadOnlyList<Spot> Up, Vector2 Side, int Building = 0)
{
    public Spot Top => Up[^1];
}

/// <summary>
/// The walls and roofs of one building that a cat reaches. It sees the building from above: each small square has the
/// height of its highest thing. The cat walks from square to square, and it jumps on a thing that is not too high.
/// </summary>
public sealed class ClimbMap
{
    // All in metres.
    private const float Cell = 0.2f;
    private const float Margin = 1;
    private const float Walks = 0.28f;
    private const float JumpsUp = 1.7f;
    private const int JumpsFar = 4; // squares
    private const float Flat = 0.07f;
    private const float LeastHigh = 0.7f;
    private const float Apart = 1.6f;
    private const float JumpCost = 3;

    private readonly Vector2 _corner;
    private readonly int _wide;
    private readonly int _deep;
    private readonly float[] _tops;
    private readonly bool[] _closed;
    private readonly int[] _before;

    /// <param name="corners">The three corners of each triangle of the walls, around the middle of the site.</param>
    /// <param name="cover">The same for the parts that go away when the player looks inside. No cat goes there.</param>
    public ClimbMap(IReadOnlyList<Vector3> corners, IReadOnlyList<Vector3> cover)
    {
        var (least, most) = (new Vector2(float.MaxValue), new Vector2(float.MinValue));
        foreach (var corner in corners)
        {
            (least, most) = (Vector2.Min(least, new(corner.X, corner.Z)), Vector2.Max(most, new(corner.X, corner.Z)));
        }
        _corner = least - new Vector2(Margin);
        (_wide, _deep) = ((int)((most.X - _corner.X + Margin) / Cell) + 1, (int)((most.Y - _corner.Y + Margin) / Cell) + 1);
        (_tops, _closed, _before) = (new float[_wide * _deep], new bool[_wide * _deep], new int[_wide * _deep]);
        Fill(corners, _tops);
        var over = new float[_wide * _deep];
        Fill(cover, over);
        for (var i = 0; i < over.Length; i++)
        {
            _closed[i] = over[i] > _tops[i] + 0.05f;
        }
        Array.Fill(_before, -1);
        Climb();
        Perches = [.. Find()];
    }

    /// <summary>The best places, the highest one first. They are not near each other.</summary>
    public IReadOnlyList<Perch> Perches { get; }

    /// <summary>The height of the highest thing at a place, or 0 on the ground.</summary>
    public float TopAt(Vector2 at) => _tops[(Math.Clamp((int)((at.X - _corner.X) / Cell), 0, _wide - 1) * _deep) + Math.Clamp((int)((at.Y - _corner.Y) / Cell), 0, _deep - 1)];

    private bool IsRim(int cell) => cell / _deep is var x && cell % _deep is var z && (x == 0 || z == 0 || x == _wide - 1 || z == _deep - 1);

    // The shortest way from the free ground around the building to each square.
    private void Climb()
    {
        var cost = new float[_tops.Length];
        Array.Fill(cost, float.MaxValue);
        var open = new PriorityQueue<int, float>();
        for (var i = 0; i < _tops.Length; i++)
        {
            if (IsRim(i))
            {
                (cost[i], _before[i]) = (0, i);
                open.Enqueue(i, 0);
            }
        }
        while (open.TryDequeue(out var cell, out var reached))
        {
            if (reached > cost[cell])
            {
                continue;
            }
            foreach (var (next, far, jumps) in Beside(cell))
            {
                var total = reached + far + (jumps ? JumpCost : 0);
                if (total < cost[next])
                {
                    (cost[next], _before[next]) = (total, cell);
                    open.Enqueue(next, total);
                }
            }
        }
    }

    private IEnumerable<(int Cell, float Far, bool Jumps)> Beside(int cell)
    {
        var (x, z) = (cell / _deep, cell % _deep);
        for (var dx = -JumpsFar; dx <= JumpsFar; dx++)
        {
            for (var dz = -JumpsFar; dz <= JumpsFar; dz++)
            {
                var (nx, nz) = (x + dx, z + dz);
                if ((dx == 0 && dz == 0) || nx < 0 || nz < 0 || nx >= _wide || nz >= _deep)
                {
                    continue;
                }
                var next = (nx * _deep) + nz;
                var (up, far) = (_tops[next] - _tops[cell], MathF.Sqrt((dx * dx) + (dz * dz)));
                if (_closed[next])
                {
                    continue;
                }
                if (Math.Max(Math.Abs(dx), Math.Abs(dz)) == 1 && Math.Abs(up) <= Walks && IsNear(cell, (nx * _deep) + z) && IsNear(cell, (x * _deep) + nz))
                {
                    yield return (next, far * Cell, false);
                }
                else if (up is > Walks and <= JumpsUp && far is >= 2 and <= JumpsFar && Stands(next) && Stands(cell) && IsFreeOver(x, z, nx, nz))
                {
                    yield return (next, far * Cell, true);
                }
            }
        }
    }

    // A step aslant needs the two squares beside it too, else it goes over a hole.
    private bool IsNear(int cell, int beside) => !_closed[beside] && Math.Abs(_tops[beside] - _tops[cell]) <= Walks;

    // A cat needs a flat place for its four feet, at least along one side.
    private bool Stands(int cell) => SideOf(cell) is not null;

    private Vector2? SideOf(int cell)
    {
        var (x, z) = (cell / _deep, cell % _deep);
        var (alongX, alongZ) = (Runs(x, z, 1, 0), Runs(x, z, 0, 1));
        return alongX < 3 && alongZ < 3 ? null : alongX >= alongZ ? Vector2.UnitX : Vector2.UnitY;
    }

    // How many squares in a line have the same height.
    private int Runs(int x, int z, int dx, int dz)
    {
        var (high, count) = (_tops[(x * _deep) + z], 1);
        for (var side = -1; side <= 1; side += 2)
        {
            for (var i = 1; i <= 4; i++)
            {
                var (nx, nz) = (x + (dx * i * side), z + (dz * i * side));
                if (nx < 0 || nz < 0 || nx >= _wide || nz >= _deep || _closed[(nx * _deep) + nz] || Math.Abs(_tops[(nx * _deep) + nz] - high) > Flat)
                {
                    break;
                }
                count++;
            }
        }
        return count;
    }

    // Nothing between the two places is higher than the arc.
    private bool IsFreeOver(int x, int z, int nx, int nz)
    {
        var most = Math.Max(_tops[(x * _deep) + z], _tops[(nx * _deep) + nz]) + 0.05f;
        for (var i = 1; i < JumpsFar; i++)
        {
            var share = i / (float)JumpsFar;
            var cell = ((int)MathF.Round(float.Lerp(x, nx, share)) * _deep) + (int)MathF.Round(float.Lerp(z, nz, share));
            if (_tops[cell] > most || _closed[cell])
            {
                return false;
            }
        }
        return true;
    }

    private IEnumerable<Perch> Find()
    {
        List<Vector2> chosen = [];
        foreach (var cell in Enumerable.Range(0, _tops.Length).Where(cell => _tops[cell] >= LeastHigh && _before[cell] >= 0 && !_closed[cell])
            .OrderByDescending(cell => MathF.Round(_tops[cell])).ThenByDescending(cell => Runs(cell / _deep, cell % _deep, 1, 0) + Runs(cell / _deep, cell % _deep, 0, 1)))
        {
            var place = Middle(cell);
            if (chosen.Count >= 8 || SideOf(cell) is not { } side || Math.Max(Runs(cell / _deep, cell % _deep, 1, 0), Runs(cell / _deep, cell % _deep, 0, 1)) < 5
                || chosen.Any(other => Vector2.Distance(other, place) < Apart))
            {
                continue;
            }
            chosen.Add(place);
            var (start, way) = WayTo(cell);
            yield return new(start, way, side);
        }
    }

    private (Spot Start, List<Spot> Way) WayTo(int goal)
    {
        List<int> cells = [goal];
        while (_before[cells[^1]] != cells[^1])
        {
            cells.Add(_before[cells[^1]]);
        }
        cells.Reverse();
        List<Spot> way = [];
        for (var i = 1; i < cells.Count; i++)
        {
            if (IsJump(cells[i - 1], cells[i]))
            {
                way.Add(SpotOf(cells[i]) with { Jump = true });
                continue;
            }

            // The last square of a straight line of steps with one slope.
            var last = i;
            for (var j = i; j < cells.Count && !IsJump(cells[j - 1], cells[j]); j++)
            {
                last = IsLine(cells, i - 1, j) ? j : last;
            }
            way.Add(SpotOf(cells[last]));
            i = last;
        }
        return (SpotOf(cells[0]), way);
    }

    private bool IsJump(int from, int to) =>
        Math.Max(Math.Abs((from / _deep) - (to / _deep)), Math.Abs((from % _deep) - (to % _deep))) > 1 || Math.Abs(_tops[from] - _tops[to]) > Walks;

    // The straight line between two squares lies on the surface, so the cat does not go through a step or over a hole.
    private bool IsLine(List<int> cells, int from, int to)
    {
        var (a, b) = (Middle(cells[from]), Middle(cells[to]));
        var (low, high) = (_tops[cells[from]], _tops[cells[to]]);
        var steps = Math.Max(1, (int)(Vector2.Distance(a, b) / (Cell / 2)));
        for (var i = 0; i <= steps; i++)
        {
            var share = i / (float)steps;
            var place = Vector2.Lerp(a, b, share);
            var cell = ((int)((place.X - _corner.X) / Cell) * _deep) + (int)((place.Y - _corner.Y) / Cell);
            if (_closed[cell] || Math.Abs(_tops[cell] - float.Lerp(low, high, share)) > 0.12f)
            {
                return false;
            }
        }
        return true;
    }

    private Spot SpotOf(int cell) => new(new(Middle(cell).X, _tops[cell], Middle(cell).Y), _tops[cell] > 0.02f);

    private Vector2 Middle(int cell) => _corner + (new Vector2((cell / _deep) + 0.5f, (cell % _deep) + 0.5f) * Cell);

    private void Fill(IReadOnlyList<Vector3> corners, float[] tops)
    {
        for (var i = 0; i < corners.Count; i += 3)
        {
            Add(tops, corners[i], corners[i + 1], corners[i + 2]);
        }
    }

    // Small pieces of the triangle, each one in the square below it.
    private void Add(float[] tops, Vector3 a, Vector3 b, Vector3 c)
    {
        static float Far(Vector3 p, Vector3 q) => new Vector2(p.X - q.X, p.Z - q.Z).Length();
        var longest = Math.Max(Far(a, b), Math.Max(Far(b, c), Far(c, a)));
        if (longest > Cell * 0.9f)
        {
            var (p, q, r) = longest == Far(a, b) ? (a, b, c) : longest == Far(b, c) ? (b, c, a) : (c, a, b);
            var middle = (p + q) / 2;
            Add(tops, p, middle, r);
            Add(tops, middle, q, r);
            return;
        }
        foreach (var point in (ReadOnlySpan<Vector3>)[a, b, c, (a + b + c) / 3])
        {
            var cell = (Math.Clamp((int)((point.X - _corner.X) / Cell), 0, _wide - 1) * _deep) + Math.Clamp((int)((point.Z - _corner.Y) / Cell), 0, _deep - 1);
            tops[cell] = Math.Max(tops[cell], point.Y);
        }
    }
}
