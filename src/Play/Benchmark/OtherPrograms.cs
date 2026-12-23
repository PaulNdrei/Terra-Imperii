using System.ComponentModel;
using System.Diagnostics;

namespace Terra.Play.Benchmark;

/// <summary>
/// Finds programs that work hard during the trip. It compares the processor time of each program before and after. A program
/// that uses only the graphics card stays hidden, but such a program also keeps the processor busy in most cases.
/// </summary>
public static class OtherPrograms
{
    private const double LeastCores = 0.3;

    public static Dictionary<int, (string Name, TimeSpan Used)> Look()
    {
        Dictionary<int, (string, TimeSpan)> found = [];
        foreach (var program in Process.GetProcesses())
        {
            using (program)
            {
                try
                {
                    found[program.Id] = (program.ProcessName, program.TotalProcessorTime);
                }
                catch (Exception error) when (error is Win32Exception or InvalidOperationException or NotSupportedException)
                {
                    // A part of the system, or a program that just ended.
                }
            }
        }
        return found;
    }

    public static IReadOnlyList<OtherProgram> Between(
        IReadOnlyDictionary<int, (string Name, TimeSpan Used)> before, IReadOnlyDictionary<int, (string Name, TimeSpan Used)> after, double seconds, int self) =>
    [
        .. after.Where(item => item.Key != self)
            .Select(item => new OtherProgram(
                item.Value.Name,
                Math.Round((item.Value.Used - (before.TryGetValue(item.Key, out var old) && old.Name == item.Value.Name ? old.Used : TimeSpan.Zero)).TotalSeconds / seconds, 2)))
            .Where(program => program.Cores >= LeastCores).OrderByDescending(program => program.Cores),
    ];
}
