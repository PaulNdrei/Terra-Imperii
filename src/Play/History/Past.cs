using Terra.Play.Words;
using Terra.Sim.Core;
using Terra.Sim.History;

namespace Terra.Play.History;

/// <summary>The part of the history that the charts show. Its last sample is this moment.</summary>
internal sealed class Past
{
    private const int MostBars = 16;
    private const int MostYears = 6;

    private readonly LifeTime _time;
    private readonly bool _isWhole;

    public Past(World world, LifeTime time)
    {
        _time = time;
        var now = HistorySystem.Now(world);
        var known = CityHistory.Of(world)?.Samples.Items ?? [];
        var from = time switch { LifeTime.Day => now.At - Calendar.TicksPerDay, LifeTime.Year => now.At - Calendar.TicksPerYear, _ => 0 };
        var first = Math.Max(0, known.ToList().FindLastIndex(sample => sample.At <= from));
        Samples = [.. known.Skip(first).Where(sample => sample.At < now.At), now];
        _isWhole = known.Count == 0 || Samples[0].At == known[0].At;

        // A city from an old save begins in the middle of its life.
        IsLate = _isWhole && Samples.Count > 1 && Samples[0].At >= CityHistory.Interval;
    }

    /// <summary>The oldest first. There is always one.</summary>
    public IReadOnlyList<Sample> Samples { get; }

    /// <summary>The game did not write down what was before the first sample.</summary>
    public bool IsLate { get; }

    public Sample First => Samples[0];

    public Sample Now => Samples[^1];

    /// <summary>The end of the keys of the texts: what a sentence compares with.</summary>
    public string Before => _isWhole || _time == LifeTime.All ? "Start" : $"{_time}";

    public IReadOnlyList<Point> Line(Func<Sample, int> value) => [.. Samples.Select(sample => new Point(sample.At, value(sample)))];

    /// <summary>The growth of a total. In a long time, some samples share a bar, so all bars have about the same width.</summary>
    public IReadOnlyList<Point> Steps(Func<Sample, int> total)
    {
        var chosen = Chosen();
        return [new(chosen[0].At, 0), .. chosen.Zip(chosen.Skip(1), (before, after) => new Point(after.At, total(after) - total(before)))];
    }

    public int Change(Func<Sample, int> value) => value(Now) - value(First);

    /// <summary>The words below the charts: the seasons, or the years of an old city.</summary>
    public IReadOnlyList<AxisWord> Axis(Texts texts)
    {
        var (from, to) = (First.At, Now.At);
        if (to - from <= Calendar.TicksPerYear + CityHistory.Interval)
        {
            return [.. Starts(Calendar.TicksPerDay).Select(at => new AxisWord(at, texts[$"season.{CityWords.Seasons[(int)Clock.SeasonOf(at)]}"]))];
        }
        var years = ((to - from) / Calendar.TicksPerYear) + 1;
        return [.. Starts(Calendar.TicksPerYear * ((years + MostYears - 1) / MostYears)).Select(at => new AxisWord(at, texts["life.year", (at / Calendar.TicksPerYear) + 1]))];

        // The first word belongs to the start of the chart, and the others to a new day or year.
        IEnumerable<long> Starts(long step)
        {
            yield return from;
            for (var at = ((from / step) + 1) * step; at < to; at += step)
            {
                yield return at;
            }
        }
    }

    private Sample[] Chosen()
    {
        var width = Math.Max(1, (((Now.At - First.At) / CityHistory.Interval) + MostBars - 1) / MostBars) * CityHistory.Interval;
        return width == CityHistory.Interval
            ? [.. Samples]
            : [.. Samples.GroupBy(sample => (sample.At - First.At + width - 1) / width).Select(group => group.Last())];
    }
}
