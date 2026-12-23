namespace Terra.Sim.Core;

/// <summary>How the ticks make days and years. At normal speed, a day takes 10 minutes.</summary>
public static class Calendar
{
    public const int TicksPerDay = 6_000;

    /// <summary>One day for each season.</summary>
    public const int DaysPerYear = 4;

    public const int TicksPerYear = TicksPerDay * DaysPerYear;
}
