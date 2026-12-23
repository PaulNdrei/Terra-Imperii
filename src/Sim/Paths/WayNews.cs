using Terra.Sim.Core;
using Terra.Sim.Terrain;

namespace Terra.Sim.Paths;

/// <summary>
/// The map changed in this tick. Not every walker knows it yet: see <see cref="Ways"/>. It is the component of its own
/// entity, which goes away when everybody knows the change.
/// </summary>
public sealed record WayNews(long Tick, OldCosts Costs);

/// <summary>The changed cells with their costs from before the change, with a text of its own for the state hash.</summary>
public sealed class OldCosts(IEnumerable<OldCost> cells)
{
    // An array, because a save can keep it.
    private readonly OldCost[] _cells = [.. cells];

    public IReadOnlyList<OldCost> Cells => _cells;

    public override string ToString() => string.Join(' ', Cells.Select(cell => $"{cell.Cell}:{cell.Before}"));
}

/// <summary>A cell, and its cost from before the change.</summary>
public readonly record struct OldCost(int Cell, byte Before);

/// <summary>The person met a new wall on the way to the goal, and walks around it until everybody knows the wall.</summary>
public sealed record Detour(Cell Goal, long Since);

/// <summary>
/// The person walks to this place first. It is the goal itself on a short walk. A new act starts without one.
/// </summary>
public sealed record Waypoint(Cell Goal, Cell At);

/// <summary>
/// Reads the map before the orders of the tick. A loaded game starts with an empty cache: without this, a new wall of its
/// first tick is not news, and people take another way than in the game that went on.
/// </summary>
public sealed class MapSystem(Ways ways) : ISystem
{
    public void Tick(World world) => ways.Refresh(world);
}

/// <summary>Writes the changes of the map into the state. It must be the last system.</summary>
public sealed class WaySystem(Ways ways) : ISystem
{
    public void Tick(World world) => ways.Tell(world);
}
