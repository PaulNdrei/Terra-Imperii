using Godot;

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

/// <summary>Parts that only some people have. Each figure has some of them, and ignores the others.</summary>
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

    // Closed eyes. No look has them: the crowd adds them to a person who sleeps.
    Lids = 1 << 20,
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
public sealed record Look(Figure Figure, Wear Wear, Color Skin, Color Hair, Color Cloth, Color Trim, float Height, float Width);

/// <summary>Makes the look of a common Roman from the number, the sex and the age. The same input gives the same look.</summary>
public static class RomanLooks
{
    private const int GrownUp = 14;
    private const int Old = 55;

    private static readonly Color[] Skins = Colors("E4B48F", "DCA782", "D9A07A", "CE9169", "BC7F58", "A06A48", "7F5238");
    private static readonly Color[] Hairs = Colors("2E211B", "3E2A1E", "523524", "6A4526", "7C5634", "96724C", "3A2620", "2A2220");
    private static readonly Color[] Greys = Colors("D8D2C6", "BDB6AB", "A39B90", "E4DFD5");

    // Wool without dye is the most common, so its colors are in the list more than once.
    private static readonly Color[] Tunics = Colors("E9DCC0", "E0D0AE", "D3BE97", "C9AF83", "E6D7B8", "B95540", "A9674A", "C98A4B", "8C9C6B", "7C9691", "7A93A3", "B7A58C", "8E7358");
    private static readonly Color[] Dresses = Colors("E9DCC0", "E0D0AE", "C96A52", "B95540", "D9A24A", "E2B95F", "8CA594", "749698", "7A93A3", "937A90", "B98E95", "9DAA6E", "D8C39C");
    private static readonly Color[] Trims = Colors("B0503A", "8F4133", "EAD9B4", "5E7F8C", "7A8A55", "C99A45", "7D4A5E", "F0E4CA");

    // A neighbor wears the same clothes in blue and green, with white edges. The colors of our people stay warm.
    private static readonly Color[] ForeignCloth = Colors("2F5F96", "3C74AE", "4F8CC4", "2C7A86", "3F9490", "6FA3C8", "8DBBD6");
    private static readonly Color[] ForeignTrims = Colors("F2EAD6", "1F3F6B", "C9DCE8", "245A66");

    /// <param name="id">The number of the person.</param>
    /// <param name="male">Man or woman.</param>
    /// <param name="age">In years.</param>
    /// <param name="isForeign">The person belongs to a neighbor.</param>
    public static Look Of(int id, bool male, int age, bool isForeign = false)
    {
        var random = new Dice(id);
        var figure = age switch
        {
            < GrownUp => male ? Figure.Boy : Figure.Girl,
            >= Old => male ? Figure.OldMan : Figure.OldWoman,
            _ => male ? Figure.Man : Figure.Woman,
        };
        var skin = random.Pick(Skins);

        // Dark skin goes with dark hair in most people.
        var hair = age >= Old ? random.Pick(Greys) : skin.Luminance < 0.42f ? Hairs[random.Below(2)] : random.Pick(Hairs);
        var cloth = Vary(random.Pick(isForeign ? ForeignCloth : male ? Tunics : Dresses), ref random);
        var trim = Vary(random.Pick(isForeign ? ForeignTrims : Trims), ref random);
        if (Mathf.Abs(trim.Luminance - cloth.Luminance) < 0.08f)
        {
            trim = (isForeign, cloth.Luminance > 0.5f) switch
            {
                (true, true) => ForeignTrims[1],
                (true, false) => ForeignTrims[0],
                (_, true) => Trims[1],
                _ => Trims[2],
            };
        }
        var tall = figure switch
        {
            Figure.Boy or Figure.Girl => 0.86f + (Mathf.Clamp(age - 3, 0, 11) * 0.066f),
            Figure.Man => 1.70f,
            Figure.OldMan => 1.65f,
            Figure.Woman => 1.61f,
            _ => 1.55f,
        };
        var wear = WearOf(figure, ref random);
        if (isForeign && wear.HasFlag(Wear.Veil))
        {
            // A dark veil looks like blue hair.
            trim = ForeignTrims[0];
        }
        return new Look(figure, wear, Vary(skin, ref random, 0.03f), hair, cloth, trim, tall * random.Between(0.955f, 1.045f), random.Between(0.93f, 1.10f));
    }

    private static Wear WearOf(Figure figure, ref Dice random)
    {
        var wear = figure switch
        {
            Figure.Man => random.Below(10) switch { < 5 => Wear.Cropped, < 9 => Wear.Curly, _ => Wear.Bald },
            Figure.Woman => random.Below(10) switch { < 4 => Wear.Bun, < 6 => Wear.HighBun, < 8 => Wear.Braid, _ => Wear.Veil },
            Figure.Boy => random.Below(2) == 0 ? Wear.Cropped : Wear.Curly,
            Figure.Girl => random.Below(3) switch { 0 => Wear.Pigtails, 1 => Wear.Bob, _ => Wear.Braid },
            Figure.OldMan => random.Below(3) == 0 ? Wear.Cropped : Wear.Bald,
            _ => random.Below(3) == 0 ? Wear.Veil : Wear.Bun,
        };
        wear |= figure switch
        {
            Figure.Man => (random.Below(3) == 0 ? Wear.Beard : 0) | (random.Below(8) switch { 0 => Wear.Cloak, 1 => Wear.Apron, _ => 0 }),
            Figure.Woman => random.Below(6) switch { 0 => Wear.Shawl, 1 => Wear.Apron, _ => 0 },
            Figure.OldMan => (random.Below(3) switch { 0 => Wear.Beard, 1 => Wear.LongBeard, _ => 0 }) | (random.Below(2) == 0 ? Wear.Drape : 0),
            Figure.OldWoman => random.Below(3) switch { 0 => Wear.Shawl, 1 => Wear.Apron, _ => 0 },
            _ => 0,
        };
        return wear;
    }

    private static Color Vary(Color color, ref Dice random, float amount = 0.06f)
    {
        var light = random.Between(1 - amount, 1 + amount);
        var warm = random.Between(-amount, amount) * 0.3f;
        return new Color(Mathf.Clamp((color.R * light) + warm, 0, 1), Mathf.Clamp(color.G * light, 0, 1), Mathf.Clamp((color.B * light) - warm, 0, 1));
    }

    private static Color[] Colors(params string[] codes) => [.. codes.Select(code => new Color(code))];

    /// <summary>Random numbers from the number of the person. They have no effect on the rules.</summary>
    private struct Dice(int id)
    {
        private uint _state = ((uint)id * 2654435761u) ^ 0x9E3779B9u;

        public int Below(int limit) => (int)(Next() % (uint)limit);

        public float Between(float low, float high) => low + ((high - low) * (Next() & 0xFFFF) / 65535f);

        public T Pick<T>(T[] list) => list[Below(list.Length)];

        private uint Next()
        {
            _state += 0x6D2B79F5u;
            var mixed = (_state ^ (_state >> 15)) * (_state | 1);
            mixed ^= mixed + ((mixed ^ (mixed >> 7)) * (mixed | 61));
            return (mixed ^ (mixed >> 14)) >> 4;
        }
    }
}
