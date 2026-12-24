using Terra.Sim.Actions;
using Terra.Sim.Core;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;

namespace Terra.Sim.Transport;

/// <summary>
/// A leader and a carrier with a stiff pole between them. The wheels roll and never slide to the side, so the way of the
/// carrier through a curve is shorter than the one of the leader.
/// </summary>
public static class Hitch
{
    // In percent of the pole.
    private const int Loose = 130;

    /// <summary>The place of the wheels after a step of the leader.</summary>
    public static Position Follow(Position wheels, Position leader, int pole) => Toward(leader, wheels, pole);

    /// <summary>
    /// The same, but the wheels go along a wall and not through its corner. A cart that hangs too far behind its leader
    /// comes free, because a bad corner must never hold it for ever.
    /// </summary>
    public static Position Behind(World world, Ways roads, Position wheels, Position leader, int pole)
    {
        var goal = Follow(wheels, leader, pole);
        if (roads.IsOpen(world, Cell.Of(wheels), Cell.Of(goal)))
        {
            return goal;
        }
        var place = Stride.Slide(world, roads, wheels, goal, false);
        return Reach.Near(place, leader, pole * Loose / 100) ? place : goal;
    }

    /// <summary>
    /// The next place of a leader who wants to go back past the own carrier: some steps around it, while the wheels turn on
    /// the spot. It is null when the leader can go straight, or when there is no room to turn.
    /// </summary>
    internal static Position? Around(Position wheels, Position from, Position to, int pace, int pole, Func<Position, bool> isFree)
    {
        long poleX = from.X - wheels.X;
        long poleZ = from.Z - wheels.Z;
        long wayX = to.X - from.X;
        long wayZ = to.Z - from.Z;
        long endX = to.X - wheels.X;
        long endZ = to.Z - wheels.Z;
        // A goal beside the carrier is inside the circle, and nobody finds it on the circle.
        if ((poleX * wayX) + (poleZ * wayZ) >= 0 || (endX * endX) + (endZ * endZ) <= (long)pole * pole)
        {
            return null;
        }
        var length = Math.Max(1, WholeMath.Root((poleX * poleX) + (poleZ * poleZ)));
        // The shorter side of the circle.
        var side = (poleX * wayZ) - (poleZ * wayX) >= 0 ? 1 : -1;
        var step = new Position(
            from.X - (int)(side * poleZ * pace / length),
            from.Z + (int)(side * poleX * pace / length));
        var place = Toward(wheels, step, pole);
        return isFree(place) ? place : null;
    }

    /// <summary>The place at this distance from the first one, on the line to the second one.</summary>
    internal static Position Toward(Position from, Position goal, int distance)
    {
        long dx = goal.X - from.X;
        long dz = goal.Z - from.Z;
        var apart = WholeMath.Root((dx * dx) + (dz * dz));
        return apart == 0 ? goal : new(from.X + (int)(dx * distance / apart), from.Z + (int)(dz * distance / apart));
    }
}
