using System.Text;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Terrain;

namespace Terra.Sim.Sight;

/// <summary>A building of another city, as it was at the last look.</summary>
/// <param name="Id">The number of its entity. The building itself can be gone.</param>
/// <param name="City">The city that owned it.</param>
/// <param name="Building">Its type, its place and its look.</param>
/// <param name="IsReady">It was not a site any more.</param>
/// <param name="First">The number of the first building in this place. It decides the age of the claim to the land.</param>
/// <param name="Told">Who told the city about it first.</param>
public sealed record KnownBuilding(int Id, int City, Building Building, bool IsReady, int First, Teller Told = Teller.Eyes);

/// <summary>How a city heard of something.</summary>
public enum Teller : byte
{
    /// <summary>The people and the buildings of the city saw it.</summary>
    Eyes,
    Messenger,
    Trader,

    /// <summary>Somebody whom the city sent only to look.</summary>
    Scout,

    /// <summary>Somebody of the other city, who came with words or goods.</summary>
    Guest,

    /// <summary>A city that shares its view.</summary>
    Friend,
}

/// <summary>
/// The looks at 8 x 8 squares, row after row: 0 for never, -1 for now, or the second after the game's start in which the
/// last look ended, plus 1.
/// </summary>
public sealed record SightPart(int[] Looks)
{
    public const int Side = 8;

    // A list in a record has only its type name as text, and the state hash needs the values.
    public override string ToString() => string.Join(' ', Looks);
}

/// <summary>
/// What one viewer saw of the land. The viewer is a city, or a traveller until the way home ends, and the map is a
/// component of it. The map never changes: a new look makes a new one, which shares all parts that stay the same.
/// </summary>
public sealed record SightMap
{
    /// <summary>The side of a square, in cells of the land.</summary>
    public const int SquareCells = 4;

    private const int SquareSize = SquareCells * Land.CellSize;
    private const int Never = 0;
    private const int InView = -1;

    // Null for a part that nobody ever saw.
    private readonly SightPart?[] _parts;
    private readonly KnownBuilding[] _buildings;

    private SightMap(int columns, int rows, SightPart?[] parts, KnownBuilding[] buildings) =>
        (Columns, Rows, _parts, _buildings) = (columns, rows, parts, buildings);

    /// <summary>The number of squares from west to east.</summary>
    public int Columns { get; }

    /// <summary>The number of squares from north to south.</summary>
    public int Rows { get; }

    /// <summary>The buildings of others that the viewer knows, in the order of their numbers.</summary>
    public IReadOnlyList<KnownBuilding> Buildings => _buildings;

    /// <summary>The map of somebody who never looked.</summary>
    internal static SightMap Of(Land land)
    {
        var (columns, rows) = (Squares(land.Columns), Squares(land.Rows));
        return new(columns, rows, new SightPart?[Parts(columns) * Parts(rows)], []);
    }

    internal bool IsWhole(Land land) => Columns == Squares(land.Columns) && Rows == Squares(land.Rows)
        && _parts?.Length == Parts(Columns) * Parts(Rows) && _parts.All(part => part is null or { Looks.Length: SightPart.Side * SightPart.Side })
        && _buildings?.All(item => item?.Building != null) == true;

    /// <summary>The number of the square, row after row. A place outside the map gives the nearest square.</summary>
    internal int Square(Position at) =>
        (Math.Clamp(at.Z / SquareSize, 0, Rows - 1) * Columns) + Math.Clamp(at.X / SquareSize, 0, Columns - 1);

    /// <summary>Somebody looks at the place now.</summary>
    public bool Sees(Position at) => Look(Square(at)) == InView;

    /// <summary>The tick of the last look, or null for never. It is exact to a second.</summary>
    public long? LastLook(Position at, long now) => Look(Square(at)) switch
    {
        Never => null,
        InView => now,
        var second => (second - 1L) * World.TicksPerSecond,
    };

    /// <summary>The map after a look. It is the same object when nothing is new.</summary>
    /// <param name="view">True for each square that the viewer sees now.</param>
    /// <param name="now">The tick.</param>
    /// <param name="buildings">The buildings of others in these squares, and in those that the viewer saw until now.</param>
    internal SightMap See(bool[] view, long now, IEnumerable<KnownBuilding> buildings)
    {
        var second = Second(now);
        return With(
            (square, look) => view[square] ? InView : look == InView ? second : look,
            _buildings.Where(item => !view[Square(item.Building.Middle)] && !Sees(item.Building.Middle)).Concat(buildings.Select(AsToldFirst)));
    }

    /// <summary>The map after somebody told what they saw. For each square, the later look is the true one.</summary>
    /// <param name="other">What they saw.</param>
    /// <param name="now">The tick.</param>
    /// <param name="city">The city that hears it. It needs no news about its own buildings.</param>
    /// <param name="teller">Who tells it, or null when the story knows that already.</param>
    internal SightMap Hear(SightMap other, long now, int city, Teller? teller = null)
    {
        var second = Second(now);
        int Told(int square) => other.Look(square) is not InView and var look ? look : second;
        bool IsNews(int square) => Look(square) is not InView and var look && Told(square) > look;
        return With(
            (square, look) => IsNews(square) ? Told(square) : look,
            _buildings.Where(item => !IsNews(Square(item.Building.Middle)))
                .Concat(other._buildings.Where(item => item.City != city && IsNews(Square(item.Building.Middle)))
                    .Select(item => AsToldFirst(teller is { } told ? item with { Told = told } : item))));
    }

    /// <summary>The map after somebody told that the building is gone.</summary>
    internal SightMap Without(int building) =>
        Find(building) == null ? this : new(Columns, Rows, _parts, [.. _buildings.Where(item => item.Id != building)]);

    /// <summary>The map with these buildings too, in the way in which somebody told of them.</summary>
    internal SightMap With(IEnumerable<KnownBuilding> buildings)
    {
        KnownBuilding[] news = [.. buildings.Where(item => Find(item.Id) == null)];
        return news.Length == 0 ? this : new(Columns, Rows, _parts, [.. _buildings.Concat(news).OrderBy(item => item.Id)]);
    }

    /// <summary>What the viewer knows about the building, or null.</summary>
    public KnownBuilding? Find(int building)
    {
        var (low, high) = (0, _buildings.Length - 1);
        while (low <= high)
        {
            var middle = (low + high) / 2;
            if (_buildings[middle].Id == building)
            {
                return _buildings[middle];
            }
            (low, high) = _buildings[middle].Id < building ? (middle + 1, high) : (low, middle - 1);
        }
        return null;
    }

    // Later looks do not change who told of the building first.
    private KnownBuilding AsToldFirst(KnownBuilding item) =>
        Find(item.Id) is { } known && known.Told != item.Told ? item with { Told = known.Told } : item;

    /// <summary>A short text for the state hash.</summary>
    public override string ToString()
    {
        var hash = 0xCBF29CE484222325;
        foreach (var text in _parts.Select(part => $"{part}").Concat(_buildings.Select(item => $"{item}")))
        {
            foreach (var letter in Encoding.UTF8.GetBytes($"{text}|"))
            {
                hash = (hash ^ letter) * 0x100000001B3;
            }
        }
        return $"SightMap {Columns}x{Rows} {hash:X16}";
    }

    private static int Squares(int cells) => (cells + SquareCells - 1) / SquareCells;

    private static int Parts(int squares) => (squares + SightPart.Side - 1) / SightPart.Side;

    private static int Second(long now) => (int)Math.Min((now / World.TicksPerSecond) + 1, int.MaxValue);

    private int Look(int square)
    {
        var (c, r) = (square % Columns, square / Columns);
        return _parts[(r / SightPart.Side * Parts(Columns)) + (c / SightPart.Side)]
            ?.Looks[(r % SightPart.Side * SightPart.Side) + (c % SightPart.Side)] ?? Never;
    }

    private SightMap With(Func<int, int, int> change, IEnumerable<KnownBuilding> buildings)
    {
        SightPart?[]? parts = null;
        for (var i = 0; i < _parts.Length; i++)
        {
            if (Changed(i, change) is { } looks)
            {
                parts ??= [.. _parts];
                parts[i] = new(looks);
            }
        }
        KnownBuilding[] known = [.. buildings.OrderBy(item => item.Id)];
        var isSame = known.AsSpan().SequenceEqual(_buildings);
        return parts == null && isSame ? this : new(Columns, Rows, parts ?? _parts, isSame ? _buildings : known);
    }

    // The new looks of a part, or null when all stay.
    private int[]? Changed(int part, Func<int, int, int> change)
    {
        var old = _parts[part]?.Looks;
        int[]? looks = null;
        var (west, north) = (part % Parts(Columns) * SightPart.Side, part / Parts(Columns) * SightPart.Side);
        for (var r = 0; r < SightPart.Side && north + r < Rows; r++)
        {
            for (var c = 0; c < SightPart.Side && west + c < Columns; c++)
            {
                var at = (r * SightPart.Side) + c;
                var before = old?[at] ?? Never;
                var next = change(((north + r) * Columns) + west + c, before);
                if (next != before)
                {
                    looks ??= old == null ? new int[SightPart.Side * SightPart.Side] : [.. old];
                    looks[at] = next;
                }
            }
        }
        return looks;
    }
}
