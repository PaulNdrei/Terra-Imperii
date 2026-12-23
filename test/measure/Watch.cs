using System.Diagnostics;
using Terra.Sim.Core;

namespace Terra.Measure;

/// <summary>Runs one system, and writes down the time and the new memory of each tick.</summary>
internal sealed class Watch(string name, Action<World> tick) : ISystem
{
    private readonly List<double> _times = [];
    private long _bytes;

    public string Name => name;

    public bool IsOn { get; set; }

    public double BytesPerTick => _times.Count == 0 ? 0 : (double)_bytes / _times.Count;

    public static Watch Of(ISystem system) => new(system.GetType().Name, system.Tick);

    public void Tick(World world)
    {
        var bytes = GC.GetAllocatedBytesForCurrentThread();
        var start = Stopwatch.GetTimestamp();
        tick(world);
        var time = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        bytes = GC.GetAllocatedBytesForCurrentThread() - bytes;
        if (IsOn)
        {
            _times.Add(time);
            _bytes += bytes;
        }
    }

    public double MeanTime => _times.Count == 0 ? 0 : _times.Average();

    /// <summary>The time that this part of the ticks does not pass, such as 500 for one half and 990 for 99 in a hundred.</summary>
    public double Time(int permille) => At(_times, permille);

    /// <summary>The value with this part of all values below it.</summary>
    public static double At(IEnumerable<double> values, int permille)
    {
        var sorted = values.Order().ToArray();
        return sorted.Length == 0 ? 0 : sorted[Math.Min(sorted.Length - 1, sorted.Length * permille / 1000)];
    }
}
