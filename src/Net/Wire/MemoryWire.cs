namespace Terra.Net.Wire;

/// <summary>Two ends in one program, for the tests. A test can make the way slow, or cut it.</summary>
public sealed class MemoryWire : IWire
{
    private readonly Queue<(double At, byte[] Bytes)> _coming = [];
    private readonly Func<double> _now;
    private MemoryWire _other;
    private int _read;
    private double _last;
    private bool _isFinished;

    private MemoryWire(Func<double> now) => (_now, _other) = (now, this);

    /// <summary>The seconds that the bytes from this end need. Bytes never overtake each other.</summary>
    public Func<double> Delay { get; set; } = () => 0;

    public bool IsOpen => !_isFinished && (!_other._isFinished || _coming.Count > 0);

    public int Waiting => 0;

    /// <summary>All bytes that this end sent.</summary>
    public long Sent { get; private set; }

    public static (MemoryWire One, MemoryWire Other) Pair(Func<double> now)
    {
        var (one, other) = (new MemoryWire(now), new MemoryWire(now));
        (one._other, other._other) = (other, one);
        return (one, other);
    }

    public void Send(ReadOnlySpan<byte> bytes)
    {
        if (_isFinished || _other._isFinished)
        {
            return;
        }
        Sent += bytes.Length;
        _last = Math.Max(_last, _now() + Delay());
        // A guest sends the number of its world from another thread.
        lock (_other._coming)
        {
            _other._coming.Enqueue((_last, bytes.ToArray()));
        }
    }

    public int Read(Span<byte> into)
    {
        lock (_coming)
        {
            if (_isFinished || !_coming.TryPeek(out var next) || next.At > _now())
            {
                return 0;
            }
            var count = Math.Min(into.Length, next.Bytes.Length - _read);
            next.Bytes.AsSpan(_read, count).CopyTo(into);
            _read += count;
            if (_read == next.Bytes.Length)
            {
                _coming.Dequeue();
                _read = 0;
            }
            return count;
        }
    }

    public void Finish() => _isFinished = true;

    public void Dispose() => _isFinished = true;
}

/// <summary>The door of a host in one program with its guests.</summary>
public sealed class MemoryDoor(Func<double> now) : IDoor
{
    private readonly Queue<IWire> _waiting = [];

    /// <summary>A new computer at the door. The answer is its end.</summary>
    public MemoryWire Knock()
    {
        var (inside, outside) = MemoryWire.Pair(now);
        _waiting.Enqueue(inside);
        Inside = inside;
        return outside;
    }

    /// <summary>The end of the host, of the last computer.</summary>
    public MemoryWire? Inside { get; private set; }

    public IWire? Accept() => _waiting.TryDequeue(out var wire) ? wire : null;

    public void Dispose() => _waiting.Clear();
}
