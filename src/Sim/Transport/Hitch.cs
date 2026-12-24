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

    // Each part is a bit less than 30 degrees, so these are more than the whole half of the circle.
    private const int MostParts = 8;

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
    public static Position? Around(Position wheels, Position from, Position to, int pace, int pole, Func<Position, bool> isFree)
    {
        // A goal beside the carrier is inside the circle, and nobody finds it on the circle.
        if (IsInFront(wheels, from, to) || Reach.Near(wheels, to, pole))
        {
            return null;
        }
        // The shorter side of the circle, or the other one when a wall stands there.
        long cross = ((long)(from.X - wheels.X) * (to.Z - from.Z)) - ((long)(from.Z - wheels.Z) * (to.X - from.X));
        var shorter = cross >= 0 ? 1 : -1;
        return Turn(shorter) ?? Turn(-shorter);

        Position? Turn(int side)
        {
            var place = Side(wheels, from, side, pace, pole);
            var at = from;
            for (var i = 0; i < MostParts && !IsInFront(wheels, at, to); i++)
            {
                at = Side(wheels, at, side, pole / 2, pole);
                if (!isFree(at))
                {
                    return null;
                }
            }
            return isFree(place) ? place : null;
        }
    }

    // The leader can go straight to this place, and the carrier only follows.
    private static bool IsInFront(Position wheels, Position leader, Position to) =>
        ((long)(leader.X - wheels.X) * (to.X - leader.X)) + ((long)(leader.Z - wheels.Z) * (to.Z - leader.Z)) >= 0;

    // A step along the circle around the wheels.
    private static Position Side(Position wheels, Position from, int side, int step, int pole)
    {
        long x = from.X - wheels.X;
        long z = from.Z - wheels.Z;
        var length = Math.Max(1, WholeMath.Root((x * x) + (z * z)));
        return Toward(wheels, new(from.X - (int)(side * z * step / length), from.Z + (int)(side * x * step / length)), pole);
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
