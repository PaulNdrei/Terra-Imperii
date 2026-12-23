using Godot;
using Terra.Play.Civilizations;

namespace Terra.Game.People;

public enum Figure : byte
{
    Man,
    Woman,
    Boy,
    Girl,
    OldMan,
    OldWoman,
}

/// <summary>
/// Parts that only some people have. Each figure of each people has some of them, and ignores the others. A hat is what
/// a person wears against the sun: straw in Rome, linen in Egypt, felt in Greece and Carthage.
/// </summary>
[Flags]
public enum Wear
{
    None = 0,
    Cropped = 1 << 0,
    Curly = 1 << 1,
    Bald = 1 << 2,
    Bun = 1 << 3,
    HighBun = 1 << 4,
    Braid = 1 << 5,
    Pigtails = 1 << 6,
    Bob = 1 << 7,
    Beard = 1 << 8,
    LongBeard = 1 << 9,
    Hat = 1 << 10,
    Veil = 1 << 11,
    Apron = 1 << 12,
    Cloak = 1 << 13,
    Shawl = 1 << 14,
    Drape = 1 << 15,

    // The armor of a soldier. It is a mesh of its own over the clothes, for each adult.
    Helmet = 1 << 16,
    Leather = 1 << 17,
    Mail = 1 << 18,
    Quiver = 1 << 19,

    // Egypt.
    Wig = 1 << 20,
    LongWig = 1 << 21,
    SideLock = 1 << 22,
    Collar = 1 << 23,
    Tunic = 1 << 24,

    // Greece: the hair in a cloth, and the fold at the hips of a woman.
    HairCloth = 1 << 25,
    Fold = 1 << 29,

    // Carthage.
    Cap = 1 << 26,
    Earrings = 1 << 27,
    Necklace = 1 << 28,
}

/// <summary>How a person looks. It is data, so another civilization can use other colors and clothes.</summary>
/// <param name="Figure">The model.</param>
/// <param name="Wear">The hair and the extra clothes.</param>
/// <param name="Skin">The color of the skin.</param>
/// <param name="Hair">The color of the hair and the beard.</param>
/// <param name="Cloth">The color of the tunic or the dress.</param>
/// <param name="Trim">The color of the borders, and of a cloak, a shawl or a veil.</param>
/// <param name="Height">In metres.</param>
/// <param name="Width">1 is normal.</param>
public sealed record Look(Figure Figure, Wear Wear, Color Skin, Color Hair, Color Cloth, Color Trim, float Height, float Width)
{
    /// <summary>The people whose bodies and clothes these are. Each one has its own model file.</summary>
    public Clothes Clothes { get; init; } = Clothes.Roman;
}
