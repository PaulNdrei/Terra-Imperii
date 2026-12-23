using Terra.Play.Civilizations;
using static Terra.Game.People.LookParts;

namespace Terra.Game.People;

/// <summary>
/// The clothes of the peoples, from part 5 of their handbooks in <c>docs/civilizations</c>. The models are in
/// <c>art/people/bodies/peoples</c>.
/// </summary>
internal static class Wardrobes
{
    /// <summary>White linen, black hair with a straight edge, and collars of beads.</summary>
    public static readonly Wardrobe Egypt = new(Clothes.Egyptian)
    {
        Skins = Colors("C99A6E", "B58458", "B58458", "9C6B45", "9C6B45", "7F5337", "64402B", "4A2F21"),
        Hairs = Colors("1C1613", "241B16", "2E211B", "3A281D"),
        Men = Colors("F3ECDB", "EFE6D0", "EFE6D0", "E9DDC2", "DCCBA3"),
        Women = Colors("F3ECDB", "F3ECDB", "EFE6D0", "EFE6D0", "E9DDC2"),
        Trims = Colors("B94A3E", "B94A3E", "3F7FB0", "3E9C98", "C98A3A"),
        Wears = new Dictionary<Figure, Wear[][]>
        {
            // A person with no hair has a shaved head.
            [Figure.Man] =
            [
                [Wear.Wig, Wear.Wig, Wear.Wig, Wear.Wig, Wear.Cropped, Wear.Cropped, Wear.Cropped, Wear.Hat, Wear.Hat, Wear.None],
                [Wear.Collar, Wear.None, Wear.None],
                [Wear.Tunic, Wear.None, Wear.None, Wear.None],
            ],
            [Figure.Woman] = [[Wear.LongWig, Wear.LongWig, Wear.LongWig, Wear.Wig], [Wear.Collar, Wear.Collar, Wear.Collar, Wear.None, Wear.None, Wear.Shawl]],
            [Figure.Boy] = [[Wear.SideLock, Wear.SideLock, Wear.Cropped]],
            [Figure.Girl] = [[Wear.SideLock, Wear.Bob, Wear.Braid]],
            [Figure.OldMan] =
            [
                [Wear.Bald, Wear.Bald, Wear.Cropped, Wear.Cropped, Wear.Hat],
                [Wear.Tunic, Wear.Tunic, Wear.None],
                [Wear.Collar, Wear.None, Wear.None],
            ],
            [Figure.OldWoman] = [[Wear.LongWig, Wear.LongWig, Wear.Bun], [Wear.Shawl, Wear.Collar, Wear.None]],
        },
    };

    /// <summary>Strong colors, patterned borders, beards and hair in a cloth.</summary>
    public static readonly Wardrobe Greece = new(Clothes.Greek)
    {
        Skins = Colors("E9C09B", "E2B48C", "E2B48C", "CF9B72", "CF9B72", "B67F58", "96653F"),
        Hairs = Colors("2E211B", "3E2A1E", "523524", "6A4526", "7C5634", "A07A48"),
        Men = Colors("EDE2CB", "EDE2CB", "EDE2CB", "E2B04A", "8C9A4F", "B4483A", "8E8A82", "7B4A6B"),
        Women = Colors("E2B04A", "E2B04A", "D98E73", "8C9A4F", "7B4A6B", "B4483A", "EDE2CB"),
        Trims = Colors("7B4A6B", "B4483A", "EDE2CB", "EDE2CB", "4E6B7A", "E2B04A"),
        HeadCloths = Colors("7B4A6B", "B4483A", "4E6B7A", "E2B04A"),
        Wears = new Dictionary<Figure, Wear[][]>
        {
            [Figure.Man] =
            [
                [Wear.Curly, Wear.Curly, Wear.Curly, Wear.Cropped, Wear.Cropped, Wear.Curly | Wear.Hat, Wear.Cropped | Wear.Hat],
                [Wear.Beard, Wear.Beard, Wear.None],
                [Wear.Drape, Wear.Drape, Wear.Cloak, Wear.None, Wear.None, Wear.None, Wear.None],
            ],
            [Figure.Woman] = [[Wear.HairCloth, Wear.HairCloth, Wear.HighBun, Wear.Bun], [Wear.Drape, Wear.None, Wear.None, Wear.None], [Wear.Fold]],
            [Figure.Boy] = [[Wear.Curly, Wear.Curly, Wear.Cropped]],
            [Figure.Girl] = [[Wear.Braid, Wear.Bun, Wear.HairCloth], [Wear.Fold]],
            [Figure.OldMan] =
            [
                [Wear.Curly, Wear.Curly, Wear.Bald, Wear.Bald, Wear.Curly | Wear.Hat],
                [Wear.LongBeard, Wear.LongBeard, Wear.Beard],
                [Wear.Drape, Wear.Drape, Wear.None],
            ],
            [Figure.OldWoman] = [[Wear.HairCloth, Wear.HairCloth, Wear.Bun], [Wear.Drape, Wear.None], [Wear.Fold]],
        },
    };

    /// <summary>Long robes with no belt, caps, full beards, smooth veils and gold.</summary>
    public static readonly Wardrobe Carthage = new(Clothes.Punic)
    {
        Skins = Colors("E3B78F", "CF9A6C", "CF9A6C", "B57F52", "B57F52", "94623D", "6F4529"),
        Hairs = Colors("211814", "2A1E18", "3A281D", "4E3424"),
        Men = Colors("EFE3C8", "EFE3C8", "C9A36A", "A9573F", "8F938C", "7B3F63"),
        Women = Colors("A9573F", "A9573F", "C9A36A", "8F938C", "7B3F63", "EFE3C8"),
        Trims = Colors("7B3F63", "7B3F63", "A9573F", "EFE3C8"),
        HeadCloths = Colors("E2B56A", "E2B56A", "C9795A", "9C5C7C", "E9D9B8"),
        Wears = new Dictionary<Figure, Wear[][]>
        {
            [Figure.Man] =
            [
                [Wear.Cropped | Wear.Hat, Wear.Cropped | Wear.Hat, Wear.Cropped | Wear.Hat, Wear.Cropped | Wear.Cap, Wear.Cropped | Wear.Cap, Wear.Cropped, Wear.Curly, Wear.Curly],
                [Wear.Beard, Wear.Beard, Wear.Beard, Wear.None],
                [Wear.Earrings, Wear.None, Wear.None, Wear.None],
                [Wear.Cloak, Wear.None, Wear.None, Wear.None, Wear.None, Wear.None],
            ],
            [Figure.Woman] = [[Wear.Veil, Wear.Veil, Wear.Veil, Wear.Bun, Wear.Braid], [Wear.Earrings, Wear.Earrings, Wear.None], [Wear.Necklace, Wear.None]],
            [Figure.Boy] = [[Wear.Cropped, Wear.Curly, Wear.Cropped | Wear.Cap]],
            [Figure.Girl] = [[Wear.Braid, Wear.Bob], [Wear.Earrings, Wear.None]],
            [Figure.OldMan] =
            [
                [Wear.Bald, Wear.Bald | Wear.Cap, Wear.Cropped | Wear.Cap, Wear.Cropped | Wear.Hat],
                [Wear.LongBeard, Wear.LongBeard, Wear.Beard],
                [Wear.Shawl, Wear.None, Wear.None],
            ],
            [Figure.OldWoman] = [[Wear.Veil, Wear.Veil, Wear.Bun], [Wear.Earrings, Wear.None], [Wear.Shawl, Wear.None, Wear.None]],
        },
    };
}
