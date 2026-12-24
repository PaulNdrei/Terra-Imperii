using Terra.Sim.Core;

namespace Terra.Sim.Sight;

/// <summary>
/// What the player chose at the start of the game about the view. It is a component of the land. A game without it has
/// <see cref="Absolute"/>, as each game from before these rules, so its state stays the same.
/// </summary>
/// <param name="IsMapKnown">Each city knows the land from the start. It does not know the buildings of others.</param>
/// <param name="HasFog">A city sees people, goods and changes only where somebody looks now.</param>
public sealed record Vision(bool IsMapKnown, bool HasFog)
{
    /// <summary>Everybody sees all.</summary>
    public static Vision Absolute { get; } = new(true, false);

    public bool IsAbsolute => IsMapKnown && !HasFog;

    public static Vision Of(World world) => world.All<Vision>() is [var item, ..] ? item.Component : Absolute;
}

/// <summary>What somebody knows about a place or a thing.</summary>
public enum View : byte
{
    Unknown,

    /// <summary>Seen before, or known from a map: the land, and the buildings as they were then.</summary>
    Remembered,

    /// <summary>Somebody looks at it now.</summary>
    Seen,
}
