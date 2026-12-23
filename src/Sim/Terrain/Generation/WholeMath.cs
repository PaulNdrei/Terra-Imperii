namespace Terra.Sim.Terrain.Generation;

/// <summary>Math with whole numbers. A share of a whole is a number from 0 to <see cref="One"/> (Q12).</summary>
internal static class WholeMath
{
    public const int One = 4096;

    /// <summary>The square root, rounded down.</summary>
    public static long Root(long value)
    {
        if (value < 2)
        {
            return Math.Max(0, value);
        }
        var root = value;
        var next = (root / 2) + 1;
        while (next < root)
        {
            root = next;
            next = (root + (value / root)) / 2;
        }
        return root;
    }

    /// <summary>0 below <paramref name="low"/>, <see cref="One"/> above <paramref name="high"/>, and a soft step between.</summary>
    public static int Smooth(long value, long low, long high)
    {
        var t = Math.Clamp((value - low) * One / (high - low), 0, One);
        return (int)(t * t * ((3 * One) - (2 * t)) / ((long)One * One));
    }
}
