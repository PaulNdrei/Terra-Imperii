using Godot;
using Terra.Play.History;

namespace Terra.Game.History;

/// <summary>
/// Where a tick and a value are on a plot. The lines and the bars of one chart have a plot each, because a stock is much
/// larger than what comes in and goes out.
/// </summary>
internal readonly struct ChartScale
{
    private readonly Rect2 _plot;
    private readonly long _from;
    private readonly long _to;

    private ChartScale(Rect2 plot, int high, int low, int unit, long from, long to)
    {
        (_plot, _from, _to) = (plot, from, Math.Max(to, from + 1));
        (High, Low) = (Nice(high, unit), -Nice(-low, unit));
        if (High == Low)
        {
            High = 2 * unit;
        }
    }

    // The mood moves on the same faces for ever, so a small change does not look like a large one.
    private const int UsualMood = 50;

    public static ChartScale OfLines(Rect2 plot, Chart chart, long from, long to)
    {
        var values = chart.Lines.SelectMany(line => line.Points).Select(point => point.Value).Append(0).Concat(chart.IsMood ? [UsualMood, -UsualMood] : []).ToArray();
        return new(plot, values.Max(), values.Min(), chart.Unit, from, to);
    }

    /// <summary>Up and down have the same scale, so the player sees at once which one is more.</summary>
    public static ChartScale OfBars(Rect2 plot, Chart chart, long from, long to)
    {
        // The bars of one moment lie on each other.
        var most = chart.Bars.SelectMany(bars => bars.Steps.Select(step => (bars.IsUp, step.At, step.Value)))
            .GroupBy(step => (step.IsUp, step.At)).Select(group => group.Sum(step => step.Value)).Append(1).Max();
        return new(plot, most, -most, 1, from, to);
    }

    public int High { get; }

    public int Low { get; }

    public float X(long at) => _plot.Position.X + (_plot.Size.X * (at - _from) / (_to - _from));

    public float Y(float value) => _plot.End.Y - (_plot.Size.Y * (value - Low) / (High - Low));

    public long At(float x) => _from + (long)((x - _plot.Position.X) / _plot.Size.X * (_to - _from));

    // A round number that is a little larger: 2, 5, 10, 20, 50 and so on.
    private static int Nice(int value, int unit)
    {
        if (value == 0)
        {
            return 0;
        }
        for (var step = unit; ; step *= 10)
        {
            foreach (var times in (int[])[2, 4, 5, 6, 8])
            {
                if (value <= step * times)
                {
                    return step * times;
                }
            }
            if (value <= step * 10)
            {
                return step * 10;
            }
        }
    }
}
