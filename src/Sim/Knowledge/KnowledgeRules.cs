using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;

namespace Terra.Sim.Knowledge;

/// <summary>The questions that the other rules and the screen ask.</summary>
public static class KnowledgeRules
{
    /// <summary>A city can forget what nobody knows any more. With false here, knowledge stays for ever.</summary>
    public static bool CanForget => true;

    /// <summary>The knowledge of the city, or null before its first tick.</summary>
    public static CityKnowledge? Of(World world, int city = Ownership.FirstCity) => Find(world, city)?.Knowledge;

    public static bool Knows(World world, Piece piece, int city = Ownership.FirstCity) => Of(world, city)?.Knows(piece) == true;

    /// <summary>The city can learn it now: it is new, and all that it needs is known.</summary>
    public static bool IsNear(CityKnowledge known, PieceKind kind) => !known.Knows(kind.Piece) && kind.Needs.All(known.Knows);

    /// <summary>The first thing that is missing on the way to the wish of the player, or null.</summary>
    internal static PieceKind? NextToWish(CityKnowledge known)
    {
        for (var wish = known.Study; wish != Piece.None && !known.Knows(wish);)
        {
            var kind = PieceKinds.Of(wish);
            if (IsNear(known, kind))
            {
                return kind;
            }
            wish = kind.Needs.First(need => !known.Knows(need));
        }
        return null;
    }

    /// <summary>The pieces that the city can find alone and learn now.</summary>
    public static IEnumerable<PieceKind> Near(World world, CityKnowledge known) =>
        PieceKinds.Book(Culture.Of(world, known.City)).Where(kind => IsNear(known, kind));

    /// <summary>Says if the people of the city know how to make this building.</summary>
    public static Refusal Check(World world, BuildingType type, int city)
    {
        return Of(world, city) is { } known && PieceKinds.Opener(type) is { } kind && !known.Knows(kind.Piece) ? Refusal.NotKnown : Refusal.None;
    }

    /// <summary>Gives a city some pieces and all that they need. Only a prepared scene and a test do this, never the rules.</summary>
    public static void Teach(World world, IEnumerable<Piece> pieces, int city = Ownership.FirstCity)
    {
        if (Of(world, city) is not { } known)
        {
            return;
        }
        var holders = new Holders(Discovery.Youngest(world, city).Order());
        foreach (var piece in PieceKinds.WithNeeds(pieces).Where(piece => !known.Knows(piece)))
        {
            Change(world, city, now => now.With(new(piece, Learning.Full, Way.Old, world.Now, null, holders)));
        }
    }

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
            || PieceKinds.Book(Culture.Of(world, city)).All(kind => kind.Piece != piece))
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
