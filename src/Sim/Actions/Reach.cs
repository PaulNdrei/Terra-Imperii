using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Terrain;

namespace Terra.Sim.Actions;

/// <summary>Who is near what.</summary>
public static class Reach
{
    /// <summary>A person can touch a thing on the ground from this distance, in millimetres.</summary>
    public const int Arm = 1_500;

    /// <summary>At the entrance of a building or inside it, or close to any other thing.</summary>
    public static bool At(World world, Position from, Entity target)
    {
        if (world.TryGet<Building>(target, out var building))
        {
            var cell = Cell.Of(from);
            return cell == building.Entrance || building.Covers(cell);
        }
        return world.TryGet<Position>(target, out var place) && Near(from, place, Arm);
    }

    public static bool Inside(World world, Position from, Entity target) =>
        world.TryGet<Building>(target, out var building) && building.Covers(Cell.Of(from));

    public static bool Near(Position a, Position b, int distance)
    {
        long dx = a.X - b.X;
        long dz = a.Z - b.Z;
        return (dx * dx) + (dz * dz) <= (long)distance * distance;
    }

    /// <summary>The cell where a walk to the target ends.</summary>
    public static Cell Goal(World world, Entity target) =>
        world.TryGet<Building>(target, out var building) ? building.Entrance : Cell.Of(world.Get<Position>(target));

    /// <summary>Each person has a small own shift, so that a group does not walk in one line.</summary>
    internal static Position Spot(Cell cell, Entity person)
    {
        var center = cell.Center;
        return new(center.X + (((person.Id * 7) % 9) - 4) * 180, center.Z + (((person.Id * 5) % 9) - 4) * 180);
    }

    /// <summary>The place of a person inside a building.</summary>
    internal static Position Spot(Building building, Entity person)
    {
        const int wall = 700;
        var (width, depth) = (building.Columns * Land.CellSize, building.Rows * Land.CellSize);
        return new(
            (building.Column * Land.CellSize) + wall + (person.Id * 613 % (width - (2 * wall))),
            (building.Row * Land.CellSize) + wall + (person.Id * 1_931 % (depth - (2 * wall))));
    }
}
