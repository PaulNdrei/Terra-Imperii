namespace Terra.Play.Maps;

/// <summary>A color with a byte for each of its parts.</summary>
public readonly record struct Tint(byte Red, byte Green, byte Blue)
{
    /// <summary>The first color at 0, and the second one at 1.</summary>
    public static Tint Mix(Tint from, Tint to, double share)
    {
        share = Math.Clamp(share, 0, 1);
        byte Part(byte a, byte b) => (byte)Math.Round(a + ((b - a) * share));
        return new(Part(from.Red, to.Red), Part(from.Green, to.Green), Part(from.Blue, to.Blue));
    }

    /// <summary>The same color with more light, or with less below 1.</summary>
    public Tint Lit(double light)
    {
        byte Part(byte part) => (byte)Math.Clamp(part * light, 0, 255);
        return new(Part(Red), Part(Green), Part(Blue));
    }
}
