using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;

namespace Terra.Sim.Knowledge;

/// <summary>What the books of all peoples say together.</summary>
public static class Books
{
    /// <summary>
    /// How this people learns a piece. A piece from outside its book has the row of the first people that has one, and
    /// then only the trade and the needs count.
    /// </summary>
    public static BookRow Row(Civilization people, Piece piece) => PeopleKinds.Of(people).Row(piece)
        ?? PeopleKinds.Known.Select(other => other.Row(piece)).First(row => row is not null)!;

    /// <summary>The piece that opens a building for the people of a city, or null when no piece does.</summary>
    /// <param name="people">The people of the city.</param>
    /// <param name="type">The type.</param>
    /// <param name="builders">Whose way to build it.</param>
    public static PieceKind? Opener(Civilization people, BuildingType type, Civilization builders)
    {
        if (people != builders)
        {
            return PieceKinds.All.FirstOrDefault(kind => kind.Opens is { People: not null } design && design.Fits(type, builders));
        }

        // The own way is open from the start when the own book has no piece for it. So nothing is closed for ever.
        foreach (var row in PeopleKinds.Of(people).Book)
        {
            if (row.Kind.Opens is { } design && design.Fits(type, builders))
            {
                return row.Kind;
            }
        }
        return null;
    }

    /// <summary>The piece gives something to this people, or it is a step to a piece that does.</summary>
    public static bool Helps(Civilization people, Piece piece)
    {
        var kind = PieceKinds.Of(piece);
        var gives = kind.Opens is { } design
            ? design.People is not null || PeopleKinds.Of(people).Builds(design.Type)
            : Gains.IsFor(kind.Gain, people);
        return gives || PieceKinds.All.Any(next => Row(people, next.Piece) is var row && row.Needs.Contains(piece)
            && (row.TradeDays > 0 || PeopleKinds.Of(people).Row(next.Piece) is not null) && Helps(people, next.Piece));
    }
}
