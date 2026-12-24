using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;

namespace Terra.Sim.Knowledge;

/// <summary>The questions that the other rules and the screen ask.</summary>
public static class KnowledgeRules
{
    /// <summary>
    /// The one switch of the whole feature. It is off until the player has a page for it. Then no city has the component,
    /// and the game plays as before. The tests turn it on with <c>GameRules.Systems(true)</c>.
    /// </summary>
    public static bool IsOn => false;

    /// <summary>A city can forget what nobody knows any more. With false here, knowledge stays for ever.</summary>
    public static bool CanForget => true;

    /// <summary>The knowledge of the city, or null when the feature is off.</summary>
    public static CityKnowledge? Of(World world, int city = Ownership.FirstCity) => Find(world, city)?.Knowledge;

    public static bool Knows(World world, Piece piece, int city = Ownership.FirstCity) => Of(world, city)?.Knows(piece) == true;

    /// <summary>The city can learn it now: it is new, and all that it needs is known.</summary>
    public static bool IsNear(CityKnowledge known, BookRow row) => !known.Knows(row.Piece) && row.Needs.All(known.Knows);

    /// <summary>The first thing that is missing on the way to the wish of the player, or null.</summary>
    internal static BookRow? NextToWish(World world, CityKnowledge known)
    {
        // A wish from an old save can be a piece that this people cannot find alone.
        var people = Culture.PeopleOf(world, known.City);
        for (var wish = known.Study; wish != Piece.None && !known.Knows(wish);)
        {
            if (people.Row(wish) is not { } row)
            {
                return null;
            }
            if (IsNear(known, row))
            {
                return row;
            }
            wish = row.Needs.First(need => !known.Knows(need));
        }
        return null;
    }

    /// <summary>The pieces that the city can find alone and learn now.</summary>
    public static IEnumerable<BookRow> Near(World world, CityKnowledge known) =>
        Culture.PeopleOf(world, known.City).Book.Where(row => IsNear(known, row));

    /// <summary>Says if the people of the city make this building, and if they know how. A building of others needs its piece.</summary>
    public static Refusal Check(World world, Design design, int city)
    {
        var (type, people) = (design.Type, Culture.Of(world, city));
        var isOwn = design.People is null || design.People == people;
        if (isOwn && !PeopleKinds.Of(people).Builds(type))
        {
            return Refusal.NotOfThisPeople;
        }

        // First the city, because many ask this and the books take longer.
        if (Of(world, city) is not { } known)
        {
            // Without the feature, a school has nothing to teach, and nobody learns from others.
            return !isOwn ? Refusal.NotOfThisPeople : type == BuildingType.School ? Refusal.NotKnown : Refusal.None;
        }
        var openers = Books.Openers(people, type, design.People ?? people);
        return openers.Count == 0 ? isOwn ? Refusal.None : Refusal.NotOfThisPeople
            : KnowsOne(known, openers) ? Refusal.None : Refusal.NotKnown;
    }

    // Apart, because a lambda in the check would cost memory also in a city without knowledge.
    private static bool KnowsOne(CityKnowledge known, IReadOnlyList<PieceKind> pieces) => pieces.Any(kind => known.Knows(kind.Piece));

    internal static void Change(World world, int city, Func<CityKnowledge, CityKnowledge> change)
    {
        if (Find(world, city) is var (entity, known))
        {
            world.Set(entity, change(known));
        }
    }

    /// <summary>The order of the player. The school first teaches what the piece needs.</summary>
    internal static Refusal Choose(World world, int city, Piece piece)
    {
        if (Of(world, city) is not { } known || known.Knows(piece)
            || Culture.PeopleOf(world, city).Row(piece) is null)
        {
            return Refusal.WrongPlace;
        }
        Change(world, city, knowledge => knowledge with { Study = piece });
        return Refusal.None;
    }

    // There is one for each city, so a list of two is faster than a table.
    private static (Entity Entity, CityKnowledge Knowledge)? Find(World world, int city)
    {
        foreach (var (entity, knowledge) in world.All<CityKnowledge>())
        {
            if (knowledge.City == city)
            {
                return (entity, knowledge);
            }
        }
        return null;
    }
}
