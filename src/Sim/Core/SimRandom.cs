namespace Terra.Sim.Core;

/// <summary>Random numbers that are the same on every computer for the same seed (SplitMix64).</summary>
public sealed class SimRandom(ulong seed)
{
    public ulong State { get; private set; } = seed;

    public ulong NextBits()
    {
        State += 0x9E3779B97F4A7C15;
        var z = State;
        z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9;
        z = (z ^ (z >> 27)) * 0x94D049BB133111EB;
        return z ^ (z >> 31);
    }

    /// <summary>A number from 0 to <paramref name="limit"/> - 1.</summary>
    public int Next(int limit)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(limit);
        return (int)(NextBits() % (ulong)limit);
    }
}
