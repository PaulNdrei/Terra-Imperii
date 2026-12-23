using Terra.Sim.Core;

namespace Terra.Play.Time;

/// <summary>
/// The hour that the sky shows at a tick. A day of the rules starts with the sunrise, and its last third is the night.
/// So the hours of the night go a little faster than the hours of the day.
/// </summary>
public static class DayHour
{
    /// <summary>The part of the day when the night starts. The rules own it, so the people go to bed at the dusk of the sky.</summary>
    public const double NightStart = (double)Clock.NightStart / Calendar.TicksPerDay;

    /// <summary>The hour of the first tick: the sun is up and the light is gold.</summary>
    public const double Morning = 7;

    /// <summary>The hour when the night starts: the sun is gone and most lamps are on.</summary>
    public const double Dusk = 20.4;

    /// <summary>The hour from 0 to 24. A part of a tick is allowed, so that the light moves in each picture.</summary>
    public static double At(double tick)
    {
        var part = tick / Calendar.TicksPerDay;
        part -= Math.Floor(part);
        var hour = part < NightStart
            ? Between(part / NightStart, Morning, Dusk, NightStart)
            : Between((part - NightStart) / (1 - NightStart), Dusk, Morning + 24, 1 - NightStart);
        return hour % 24;
    }

    // A curve with the speed of a normal clock at both ends. So the sky never changes its speed suddenly.
    private static double Between(double part, double from, double to, double length)
    {
        var (square, cube) = (part * part, part * part * part);
        var end = (3 * square) - (2 * cube);
        return from + ((to - from) * end) + (24 * length * (cube - (2 * square) + part + cube - square));
    }
}
