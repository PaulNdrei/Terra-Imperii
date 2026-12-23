using System.Collections.Immutable;

namespace Terra.Sim.Goods;

public enum Good : byte
{
    None,
    Wood,
    Stone,
    Grain,
    Flour,
    Bread,
    Water,

    /// <summary>The screen draws it as the tool of the work: an axe, a pick or a sickle.</summary>
    Tool,

    // The arms. A weapon is the load of one hand, and a shield takes the place of the tool.
    Spear,
    Sword,
    Sling,
    Shield,

    Wool,

    /// <summary>A warm tunic and a cloak for one person.</summary>
    Clothes,
}

/// <summary>What a good is like for the person who carries it.</summary>
/// <param name="Weight">The weight of one unit, in kilograms.</param>
/// <param name="Hands">The hands that a load of it needs.</param>
/// <param name="MostInLoad">The most units in one load, for a very strong person.</param>
/// <param name="Stored">A store keeps it. Water stays at the well.</param>
public sealed record GoodKind(int Weight, int Hands, int MostInLoad, bool Stored);

public static class GoodKinds
{
    public const int Count = 14;

    private static readonly GoodKind[] Kinds =
    [
        new(0, 0, 0, false),
        new(20, 2, 2, true), // Wood: a log
        new(20, 2, 2, true), // Stone: a block
        new(15, 1, 3, true), // Grain: a sack
        new(15, 1, 3, true), // Flour: a sack
        new(1, 1, 12, true), // Bread: a loaf, in a basket
        new(12, 1, 2, false), // Water: a jar
        new(4, 1, 1, true), // Tool
        new(2, 1, 1, false), // Spear: only a training ground keeps the arms
        new(1, 1, 1, false), // Sword
        new(1, 1, 1, false), // Sling
        new(6, 1, 1, false), // Shield
        new(5, 1, 6, true), // Wool: a bundle
        new(4, 1, 6, true), // Clothes: a folded set
    ];

    /// <summary>Each good, without <see cref="Good.None"/>. A loop over it makes no object.</summary>
    public static ImmutableArray<Good> All { get; } = [.. Enumerable.Range(1, Count - 1).Select(good => (Good)good)];

    public static GoodKind Of(Good good) => Kinds[(int)good];

    /// <summary>A weapon or a shield.</summary>
    public static bool IsArm(Good good) => IsWeapon(good) || good == Good.Shield;

    public static bool IsWeapon(Good good) => good is Good.Spear or Good.Sword or Good.Sling;
}
