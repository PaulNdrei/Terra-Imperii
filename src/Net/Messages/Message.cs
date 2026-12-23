using Terra.Sim.Orders;

namespace Terra.Net.Messages;

/// <summary>What two computers say to each other.</summary>
internal abstract record Message;

/// <summary>The first words of a guest. Its format never changes.</summary>
internal sealed record Hello(int Format, string Version, string Name) : Message;

/// <summary>The last words: the host refuses, or somebody leaves. Its format never changes.</summary>
internal sealed record Closed(Reason Reason, string Version) : Message;

internal sealed record Welcome(int Player) : Message;

internal sealed record PlayerList(IReadOnlyList<Player> Players) : Message;

/// <summary>A city comes, in parts.</summary>
/// <param name="City">The number of this city in this connection.</param>
/// <param name="Tick">The tick that it runs next.</param>
/// <param name="Size">All bytes of the parts.</param>
/// <param name="IsAgain">The worlds were different, so the guest gets it again.</param>
/// <param name="Leaders">Who leads which person now.</param>
internal sealed record CityStart(int City, long Tick, int Size, bool IsAgain, IReadOnlyList<Leader> Leaders) : Message;

internal sealed record CityPart(byte[] Bytes) : Message;

/// <summary>All orders of one tick, in their sequence.</summary>
internal sealed record Turn(long Tick, IReadOnlyList<Given> Orders) : Message;

/// <summary>A guest gives an order. The host chooses the tick.</summary>
internal sealed record Wish(Order Order) : Message;

/// <summary>A guest ran all ticks before this one.</summary>
internal sealed record Reached(int City, long Tick) : Message;

internal sealed record HashOf(int City, long Tick, ulong Value) : Message;

/// <summary>The city waits for these players.</summary>
internal sealed record WaitFor(IReadOnlyList<int> Players) : Message;

/// <summary>"I am still here."</summary>
internal sealed record Ping : Message;

/// <summary>An order with its player.</summary>
internal sealed record Given(int Player, Order Order);

internal sealed record Leader(int Person, int Player);

/// <summary>One of the people at the computers.</summary>
public sealed record Player(int Id, string Name);

/// <summary>Why a connection ended.</summary>
public enum Reason : byte
{
    /// <summary>The other side left.</summary>
    Left,

    /// <summary>The two games have different versions.</summary>
    OtherVersion,

    /// <summary>No place is free.</summary>
    Full,

    /// <summary>A message made no sense.</summary>
    Damaged,

    /// <summary>The computer did not go on for a long time.</summary>
    TooSlow,

    /// <summary>The two worlds were different again and again.</summary>
    Different,

    /// <summary>The other side is silent.</summary>
    Lost,
}
