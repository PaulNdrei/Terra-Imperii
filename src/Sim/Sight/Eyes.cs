using Terra.Sim.Core;
using Terra.Sim.Terrain;

namespace Terra.Sim.Sight;

/// <summary>
/// How far somebody sees: from a hill more, in a forest less, and at night half. Everybody in one square of the
/// <see cref="SightMap"/> sees the same, so a full street costs no more than one person. The heights and the trees are a
/// cache: only the land and the trees decide.
/// </summary>
internal sealed class Eyes
{
    // In squares of 8 m.
    private const int Person = 8;
    private const int InForest = 3;
    private const int House = 6;
    private const int MostFromHill = 8;

    /// <summary>What a messenger tells about the own city.</summary>
    public const int Story = 3;

    /// <summary>With so many trees in a square, nobody sees far.</summary>
    private const int Forest = 3;

    /// <summary>Each step of this height above the land around gives one more square.</summary>
    private const int HillStep = 2_500;

    /// <summary>How far away the land around a hill is.</summary>
    private const int HillFoot = 48_000;

    private World? _world;
    private long _seenTrees;
    private SightMap _squares = null!;
    private int[] _hills = [];
    private int[] _trees = [];

    // The look of this moment.
    private int[] _ranges = [];
    private bool[] _view = [];

    /// <summary>True for each square that somebody sees. The next look uses the same list again.</summary>
    public bool[] View
    {
        get
        {
            Array.Clear(_view);
            for (var square = 0; square < _ranges.Length; square++)
            {
                if (_ranges[square] > 0)
                {
                    Paint(square % _squares.Columns, square / _squares.Columns, _ranges[square]);
                }
            }
            return _view;
        }
    }

    /// <summary>A new look with no eyes yet.</summary>
    public void Open(World world)
    {
        if (_world != world)
        {
            var land = world.All<Land>()[0].Component;
            (_world, _seenTrees, _squares) = (world, -1, SightMap.Of(land));
            var count = _squares.Columns * _squares.Rows;
            (_ranges, _view) = (new int[count], new bool[count]);
            _hills = [.. Enumerable.Range(0, count).Select(square => Hill(land, square))];
        }
        if (_seenTrees != world.Revision<Tree>())
        {
            _seenTrees = world.Revision<Tree>();
            _trees = new int[_ranges.Length];
            foreach (var (tree, _) in world.All<Tree>())
            {
                _trees[_squares.Square(world.Get<Position>(tree))]++;
            }
        }
        Array.Clear(_ranges);
    }

    public void AddPerson(Position at, long now)
    {
        var square = _squares.Square(at);
        Add(square, _trees[square] >= Forest ? InForest : Person + _hills[square], now);
    }

    public void AddHouse(Position at, long now)
    {
        var square = _squares.Square(at);
        Add(square, House + _hills[square], now);
    }

    public void Add(Position at, int range) => _ranges[_squares.Square(at)] = range;

    private void Add(int square, int range, long now) =>
        _ranges[square] = Math.Max(_ranges[square], Clock.IsNight(now) ? range / 2 : range);

    private int Hill(Land land, int square)
    {
        const int side = SightMap.SquareCells * Land.CellSize;
        var (x, z) = ((square % _squares.Columns * side) + (side / 2), (square / _squares.Columns * side) + (side / 2));
        var around = 0;
        for (var i = 0; i < 9; i++)
        {
            // The water of the sea and not its ground: else each beach is a hill.
            around += i == 4 ? 0 : Math.Max(0, land.HeightAt(x + (((i % 3) - 1) * HillFoot), z + (((i / 3) - 1) * HillFoot)));
        }
        return Math.Clamp((land.HeightAt(x, z) - (around / 8)) / HillStep, 0, MostFromHill);
    }

    // A disc, row after row from its middle: each row is as wide as the last one, or narrower.
    private void Paint(int column, int row, int range)
    {
        var half = range;
        for (var away = 0; away <= range; away++)
        {
            while ((half * half) + (away * away) > range * range)
            {
                half--;
            }
            var (west, east) = (Math.Max(0, column - half), Math.Min(_squares.Columns - 1, column + half));
            foreach (var r in (ReadOnlySpan<int>)[row - away, row + away])
            {
                if (r >= 0 && r < _squares.Rows)
                {
                    Array.Fill(_view, true, (r * _squares.Columns) + west, east - west + 1);
                }
            }
        }
    }
}
