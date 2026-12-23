using Terra.Sim.Core;

namespace Terra.Sim.Terrain.Generation;

/// <summary>Soft random shapes that are the same on every computer (gradient noise).</summary>
internal sealed class FixedNoise(ulong seed)
{
    private const int One = WholeMath.One;

    /// <summary>A random number for one place of one layer. It has no state, so the order of the calls has no effect.</summary>
    public ulong Hash(int layer, int x, int z)
    {
        var bits = seed;
        bits = Mix(bits ^ (uint)layer);
        bits = Mix(bits ^ (uint)x);
        return Mix(bits ^ (uint)z);
    }

    /// <summary>A number from 0 to <paramref name="limit"/> - 1 for one place of one layer.</summary>
    public int Below(int limit, int layer, int x, int z) => (int)(Hash(layer, x, z) % (ulong)limit);

    /// <summary>A value from about -4096 to 4096. It changes softly, about once in each <paramref name="period"/> millimetres.</summary>
    public int At(int layer, int x, int z, int period)
    {
        var (column, row) = (FloorDivide(x, period), FloorDivide(z, period));
        var east = (int)((x - ((long)column * period)) * One / period);
        var south = (int)((z - ((long)row * period)) * One / period);
        var north = Blend(Slope(layer, column, row, east, south), Slope(layer, column + 1, row, east - One, south), Fade(east));
        var below = Blend(
            Slope(layer, column, row + 1, east, south - One),
            Slope(layer, column + 1, row + 1, east - One, south - One),
            Fade(east));
        return Blend(north, below, Fade(south));
    }

    private static ulong Mix(ulong value)
    {
        value += 0x9E3779B97F4A7C15;
        value = (value ^ (value >> 30)) * 0xBF58476D1CE4E5B9;
        value = (value ^ (value >> 27)) * 0x94D049BB133111EB;
        return value ^ (value >> 31);
    }

    private static int FloorDivide(int value, int by) => (value / by) - (value % by < 0 ? 1 : 0);

    private static int Fade(long t) => (int)(t * t * t * ((t * ((6 * t) - (15 * One))) + (10L * One * One)) >> 48);

    private static int Blend(int from, int to, int share) => from + (int)((long)(to - from) * share / One);

    // Eight directions. A straight one is as long as a diagonal one: 1448/1024 is the root of 2.
    private int Slope(int layer, int column, int row, int east, int south) =>
        (Hash(layer, column, row) & 7) switch
        {
            0 => east + south,
            1 => east - south,
            2 => south - east,
            3 => -east - south,
            4 => east * 1448 / 1024,
            5 => -east * 1448 / 1024,
            6 => south * 1448 / 1024,
            _ => -south * 1448 / 1024,
        };
}
