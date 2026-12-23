using Terra.Net.Messages;

namespace Terra.Net.Sharing;

/// <summary>The closed turns of the host, as long as somebody still needs them. Each one is written only once.</summary>
internal sealed class TurnBook
{
    private readonly Dictionary<long, (Turn Turn, byte[] Written)> _turns = [];

    /// <summary>The first tick that is still here.</summary>
    public long Oldest { get; private set; }

    public int Count => _turns.Count;

    public void Begin(long tick)
    {
        _turns.Clear();
        Oldest = tick;
    }

    public void Add(Turn turn) => _turns[turn.Tick] = (turn, MessageFormat.Write(turn));

    public Turn At(long tick) => _turns[tick].Turn;

    /// <summary>The bytes of a turn, or null when it is not closed yet.</summary>
    public byte[]? WrittenAt(long tick) => _turns.TryGetValue(tick, out var item) ? item.Written : null;

    /// <summary>Forgets the turns before this tick.</summary>
    public void Forget(long tick)
    {
        for (; Oldest < tick; Oldest++)
        {
            _turns.Remove(Oldest);
        }
    }
}
