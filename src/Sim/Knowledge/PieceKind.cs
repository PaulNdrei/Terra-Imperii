using Terra.Sim.Buildings;

namespace Terra.Sim.Knowledge;

/// <summary>What a piece is, for every people. How a people learns it is in its book, as a <see cref="BookRow"/>.</summary>
/// <param name="piece">The name.</param>
/// <param name="realm">Its family.</param>
public sealed class PieceKind(Piece piece, Realm realm)
{
    public Piece Piece => piece;

    public Realm Realm => realm;

    /// <summary>
    /// The building that nobody can start without it, or null. With a people, it is the building of this people, and a
    /// city of another one builds it in the same way. Without one, each people has its own.
    /// </summary>
    public Design? Opens { get; init; }

    /// <summary>The number that it makes better, or None.</summary>
    public Gain Gain { get; init; }

    /// <summary>What it adds to that number, in percent of the first value.</summary>
    public int Percent { get; init; }
}
