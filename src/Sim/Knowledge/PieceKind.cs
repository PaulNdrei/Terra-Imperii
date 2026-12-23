using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;

namespace Terra.Sim.Knowledge;

/// <summary>One row of the table. All ways fill the same bar, so lessons, work and trade help each other.</summary>
/// <param name="piece">The name.</param>
/// <param name="realm">Its family.</param>
/// <param name="lessons">The price in a school. The recipe of the school says what one lesson uses.</param>
/// <param name="needs">The pieces that the city must know first.</param>
public sealed class PieceKind(Piece piece, Realm realm, int lessons, params Piece[] needs)
{
    public Piece Piece => piece;

    public Realm Realm => realm;

    public int Lessons => lessons;

    public IReadOnlyList<Piece> Needs => needs;

    /// <summary>The work that teaches it, or None.</summary>
    public Skill Skill { get; init; }

    /// <summary>The ticks of this work that the whole city needs. All its workers count together.</summary>
    public int Practice { get; init; }

    /// <summary>The days of trade with a city that knows it, or 0 when nobody speaks about it.</summary>
    public int TradeDays { get; init; }

    /// <summary>The building that nobody can start without it, or null.</summary>
    public BuildingType? Opens { get; init; }

    /// <summary>The number that it makes better, or None.</summary>
    public Gain Gain { get; init; }

    /// <summary>What it adds to that number, in percent of the first value.</summary>
    public int Percent { get; init; }
}

/// <summary>The pieces that each civilization can find alone. A piece of another one comes only with a trade.</summary>
public static class PieceKinds
{
    /// <summary>Every piece of every civilization, once.</summary>
    public static IReadOnlyList<PieceKind> All { get; } =
        [.. Enum.GetValues<Civilization>().SelectMany(Book).DistinctBy(kind => kind.Piece).OrderBy(kind => kind.Piece)];

    // A new building with no piece is open from the start.
    private static readonly PieceKind?[] Openers =
        [.. Enum.GetValues<BuildingType>().Select(type => All.FirstOrDefault(kind => kind.Opens == type))];

    /// <summary>The table of a civilization. One with no table of its own uses the Roman one.</summary>
    public static IReadOnlyList<PieceKind> Book(Civilization civilization) => civilization switch
    {
        _ => RomanBook.Kinds,
    };

    public static PieceKind Of(Piece piece) => All[(int)piece - 1];

    /// <summary>These pieces and all that must come before them, in the order of the list.</summary>
    internal static IReadOnlyList<Piece> WithNeeds(IEnumerable<Piece> pieces)
    {
        SortedSet<Piece> all = [];
        var open = new Stack<Piece>(pieces);
        while (open.TryPop(out var piece))
        {
            if (all.Add(piece))
            {
                foreach (var need in Of(piece).Needs)
                {
                    open.Push(need);
                }
            }
        }
        return [.. all];
    }

    /// <summary>The piece that opens this building, or null when everybody can build it.</summary>
    public static PieceKind? Opener(BuildingType type) => Openers[(int)type];
}
