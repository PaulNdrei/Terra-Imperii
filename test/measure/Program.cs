// `bun run measure-rules [people ...] [--ticks=3000] [--runs=1]`: the time and the new memory of each system in one tick.
// Compare only runs on the same machine.
using System.Globalization;
using Terra.Measure;
using Terra.Sim;
using Terra.Sim.Citizens;
using Terra.Sim.Core;

// The compiler of .NET makes the code faster while it runs, and the people need a moment to begin their work.
const int WarmUp = 600;

// The ticks between two orders of the player.
const int OrderPause = 300;
var ticks = Option("ticks", 3_000);
var runs = Option("runs", 1);
int[] sizes = [.. args.Where(word => !word.StartsWith("--", StringComparison.Ordinal)).Select(word => int.Parse(word, CultureInfo.InvariantCulture))];
foreach (var size in sizes.Length > 0 ? sizes : [100, 300, 1_000])
{
    var results = Enumerable.Range(0, runs).Select(_ => Run(size, ticks)).ToArray();
    Print(results);
}

int Option(string name, int usual) =>
    args.FirstOrDefault(word => word.StartsWith($"--{name}=", StringComparison.Ordinal)) is { } word
        ? int.Parse(word.AsSpan(name.Length + 3), CultureInfo.InvariantCulture)
        : usual;

static Result Run(int people, int ticks)
{
    var start = GrownCity.Create(people);
    Watch[] systems = [.. GameRules.Systems().Select(Watch.Of)];
    var world = start.Copy(systems);
    // The rules run beside the picture, so each tick ends with a copy for the screen. The next tick pays for it.
    var copy = new Watch("(copy for screen)", world => GC.KeepAlive(world.Copy([])));
    var whole = new Watch("whole tick", world =>
    {
        world.Tick();
        copy.Tick(world);
    });
    var cleanings = 0;
    for (var i = 0; i < WarmUp + ticks; i++)
    {
        if (i == WarmUp)
        {
            cleanings = GC.CollectionCount(0);
            foreach (var watch in (Watch[])[whole, .. systems, copy])
            {
                watch.IsOn = true;
            }
        }
        if (i % OrderPause == 0)
        {
            GrownCity.Extend(world);
        }
        whole.Tick(world);
    }
    return new(people, world.All<Citizen>().Count, world.StateHash(), GC.CollectionCount(0) - cleanings, [whole, .. systems, copy]);
}

// Each number is the middle one of all runs.
static void Print(Result[] results)
{
    var first = results[0];
    string Middle(int row, Func<Watch, double> value, string format) =>
        Watch.At(results.Select(result => value(result.Watches[row])), 500).ToString(format, CultureInfo.InvariantCulture);
    Console.WriteLine($"{first.Start} people at the start, {first.End} at the end, hash {string.Join(' ', results.Select(result => $"{result.Hash:x16}").Distinct())}, "
        + $"{string.Join(' ', results.Select(result => result.Cleanings))} memory cleanings");
    Console.WriteLine();
    Console.WriteLine($"| {"System",-18} | Mean ms | Middle ms | Slowest 1% ms | Slowest ms | kB in a tick |");
    Console.WriteLine($"| {new string('-', 18)} | ------: | --------: | ------------: | ---------: | -----------: |");
    for (var i = 0; i < first.Watches.Length; i++)
    {
        Console.WriteLine($"| {first.Watches[i].Name,-18} | {Middle(i, watch => watch.MeanTime, "0.000"),7} | {Middle(i, watch => watch.Time(500), "0.000"),9} | {Middle(i, watch => watch.Time(990), "0.00"),13} | "
            + $"{Middle(i, watch => watch.Time(1_000), "0.0"),10} | {Middle(i, watch => watch.BytesPerTick / 1_000, "0.0"),12} |");
    }
    Console.WriteLine();
}

internal sealed record Result(int Start, int End, ulong Hash, int Cleanings, Watch[] Watches);
