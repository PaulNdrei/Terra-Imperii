using Terra.Net.Messages;
using Terra.Sim.Core;

namespace Terra.Net.Sharing;

/// <summary>A copy of the world at one tick, with its hash as soon as a thread has it.</summary>
internal sealed class Snapshot(World world, IReadOnlyList<Leader> leaders)
{
    public long Tick { get; } = world.Now;

    public World World => world;

    /// <summary>Who led which person at that tick.</summary>
    public IReadOnlyList<Leader> Leaders => leaders;

    public ulong? Hash { get; set; }
}

/// <summary>The copies of the last seconds. After a difference, they are the proof and the way back.</summary>
internal sealed class Snapshots
{
    // A hash of another computer can come this many seconds late.
    private const int Most = 6;
    private readonly Queue<Snapshot> _all = [];

    public long? Oldest => _all.TryPeek(out var first) ? first.Tick : null;

    public Snapshot Keep(World rules, IReadOnlyList<Leader> leaders)
    {
        var made = new Snapshot(rules.Copy([]), leaders);
        _all.Enqueue(made);
        if (_all.Count > Most)
        {
            _all.Dequeue();
        }
        return made;
    }

    public Snapshot? At(long tick) => _all.FirstOrDefault(copy => copy.Tick == tick);

    public void Clear() => _all.Clear();
}
