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
    private const int MostAtOnce = 6_000;
    private const int MostInSecond = 600;
    private double _allowed = MostAtOnce;

    public Line Line => line;

    public int Id { get; set; }

    public string Name { get; set; } = "";

    public PeerStage Stage { get; set; }

    /// <summary>When the stage began, or when the guest last went on.</summary>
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

    /// <summary>Counts a message. It is false when a computer sends far more than any player can.</summary>
    public bool Allows(double secondsSinceLast)
    {
        _allowed = Math.Min(MostAtOnce, _allowed + (secondsSinceLast * MostInSecond)) - 1;
        return _allowed >= 0;
    }
}
