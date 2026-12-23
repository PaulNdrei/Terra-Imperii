using Terra.Net.Messages;

namespace Terra.Net.Sharing;

internal enum PeerStage : byte
{
    /// <summary>It did not say hello yet.</summary>
    Greeting,

    /// <summary>It needs a city, and the rules must give a copy at their next tick.</summary>
    NeedsCity,

    /// <summary>It gets the city and runs the ticks that it missed. Nobody waits for it.</summary>
    Loading,

    Playing,
}

/// <summary>A guest, as the host sees it.</summary>
internal sealed class Peer(Line line, long since)
{
    internal const double SecondsForHello = 5;
    private const double SecondsForCity = 180;
    internal const double SecondsStill = 60;
    private const int MostAtOnce = 6_000;
    private const int MostInSecond = 600;
    private const int MostWaitingBytes = 256 << 10;

    // A computer with two ticks in a second can stay. The normal speed is ten.
    private const double SecondsForTick = 0.5;
    private double _allowed = MostAtOnce;
    private double _counted;
    private double _late;

    public Line Line => line;

    /// <summary>When the guest came.</summary>
    public long Came { get; } = since;

    public int Id { get; set; }

    public string Name { get; set; } = "";

    public PeerStage Stage { get; set; }

    /// <summary>When the stage began.</summary>
    public long Since { get; set; } = since;

    /// <summary>The number of its city. Words about an older city do not count.</summary>
    public int City { get; set; }

    /// <summary>The bytes of the city, when they are ready.</summary>
    public byte[]? Bytes { get; set; }

    public int BytesSent { get; set; }

    /// <summary>The next turn to send.</summary>
    public long NextTurn { get; set; }

    /// <summary>The guest ran all ticks before this one.</summary>
    public long Reached { get; set; }

    public int Repairs { get; set; }

    /// <summary>The hashes that wait for the one of the host.</summary>
    public Dictionary<long, ulong> Hashes { get; } = [];

    /// <summary>The guest runs its newest city. Before that, its orders are still about the old one.</summary>
    public bool HasCity { get; set; }

    /// <summary>Counts a message. It is false when a computer sends far more than any player can.</summary>
    /// <param name="now">The seconds since the guest came.</param>
    public bool Allows(double now)
    {
        _allowed = Math.Min(MostAtOnce, _allowed + ((now - _counted) * MostInSecond)) - 1;
        _counted = now;
        return _allowed >= 0;
    }

    /// <summary>
    /// Counts how long the others wait. Each tick takes a part away. So a slow computer stays, and one that almost stands
    /// still does not.
    /// </summary>
    /// <param name="isLate">The city waits for this guest now.</param>
    /// <param name="seconds">The seconds since the last look.</param>
    /// <param name="time">The clock of the host.</param>
    public bool IsTooSlow(bool isLate, double seconds, TimeProvider time) => Stage switch
    {
        PeerStage.Playing => isLate && (_late += seconds) > SecondsStill,
        PeerStage.Greeting => time.GetElapsedTime(Since).TotalSeconds > SecondsForHello,
        _ => time.GetElapsedTime(Since).TotalSeconds > SecondsForCity,
    };

    public void GoOn(long ticks) => _late = Math.Max(0, _late - (ticks * SecondsForTick));

    /// <summary>
    /// Sends the next parts of the city, and then its turns. The parts wait for the wire, so a slow network never fills the
    /// memory.
    /// </summary>
    public void Feed(TurnBook turns)
    {
        if (Bytes is not { } city)
        {
            return;
        }
        while (BytesSent < city.Length && CanSend)
        {
            var size = Math.Min(MessageFormat.PartBytes, city.Length - BytesSent);
            Line.Send(new CityPart(city[BytesSent..(BytesSent + size)]));
            BytesSent += size;
        }
        while (BytesSent == city.Length && CanSend && turns.WrittenAt(NextTurn) is { } turn)
        {
            Line.SendWritten(turn);
            NextTurn++;
        }
    }

    private bool CanSend => Line.IsOpen && Line.Waiting < MostWaitingBytes;
}
