using Terra.Sim.Core;

namespace Terra.Sim.Orders;

/// <summary>
/// The orders of each tick, when several computers play in one city. Each computer runs a tick only with the same orders,
/// so the worlds stay equal. A clock asks this before each tick.
/// </summary>
public interface ITurns
{
    /// <summary>A clock begins to run this world.</summary>
    void Begin(World rules);

    /// <summary>An order of the player of this computer. It comes back in the orders of a later tick.</summary>
    void Give(Order order);

    /// <summary>The orders of this player that a world at this tick does not have yet. The screen shows them at once.</summary>
    IReadOnlyList<Order> OnTheWay(long shown);

    /// <summary>All orders of the next tick, or null when the clock must wait for another computer.</summary>
    IReadOnlyList<Order>? Take(World rules);

    /// <summary>The world has one more tick.</summary>
    void Ran(World rules);

    /// <summary>This computer is behind the others, so the next tick must not wait for its time.</summary>
    bool IsBehind(World rules);
}
