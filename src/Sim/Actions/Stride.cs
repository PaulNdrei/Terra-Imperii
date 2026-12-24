using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Combat;
using Terra.Sim.Core;
using Terra.Sim.Forests;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;
using Terra.Sim.Transport;

namespace Terra.Sim.Actions;

/// <summary>
/// The steps of a body that the player leads by hand: straight to a place, with no search for a way. Walls, deep water
/// and steep ground stop it. The screen uses the same methods, so that the body obeys before the rules answer.
/// </summary>
public static class Stride
{
    /// <summary>The body stays this far from a wall, in millimetres.</summary>
    public const int Girth = 250;

    // From the middle of a normal tree to the middle of the body.
    private const int Trunk = 650;

    /// <summary>
    /// The back of a quarry is rock. The middle of the body stays this far from the back side, in millimetres. A test
    /// compares it with the model.
    /// </summary>
    public const int Rock = 4_000;

    /// <summary>The longest step of a tick at this place, in millimetres.</summary>
    public static int Pace(World world, Ways ways, Entity person, Position at)
    {
        var cost = ways.Cost(world, Cell.Of(at)) is var known and > 0 ? known : CostMap.Flat;
        return Carriers.Pace(world, person, Math.Max(CostMap.Flat / 2, cost));
    }

    /// <summary>
    /// The place after a short step, shorter than a cell. At a wall, the part of the step along the wall stays. An enemy
    /// keeps some room.
    /// </summary>
    public static Position Slide(World world, Ways ways, Entity person, Position from, Position to) => Slide(world, ways, person, from, to, true);

    // The search for the trees is slow, and nobody else who walks goes around a trunk.
    internal static Position Slide(World world, Ways ways, Entity person, Position from, Position to, bool seesTrees)
    {
        var place = Slide(world, ways, from, to, seesTrees);
        var free = Elbows.Around(world, person, from, place);
        return free == place || IsFree(world, ways, from, free) ? free : from;
    }

    /// <summary>The same for a thing with no enemy, such as the wheels of a cart.</summary>
    internal static Position Slide(World world, Ways ways, Position from, Position to, bool seesTrees)
    {
        var land = Placement(world);
        to = BeforeRock(world, from, to);
        var x = Math.Clamp(to.X, Girth, (land.Columns * Land.CellSize) - Girth - 1);
        var z = Math.Clamp(to.Z, Girth, (land.Rows * Land.CellSize) - Girth - 1);
        var side = Along(from.X, x, at => IsFree(world, ways, from, new(at, from.Z)));
        var place = new Position(side, Along(from.Z, z, at => IsFree(world, ways, new(side, from.Z), new(side, at))));
        return seesTrees ? AroundTrees(world, ways, from, place) : place;
    }

    // The body slides along the rock. Someone who already stands in it, such as a worker, can only go out.
    private static Position BeforeRock(World world, Position from, Position to)
    {
        foreach (var (entity, building) in world.All<Building>())
        {
            if (building.Type != BuildingType.Quarry || !building.Covers(Cell.Of(from)) || IsOnlyPlanned(world, entity))
            {
                continue;
            }
            var (left, top) = (building.Column * Land.CellSize, building.Row * Land.CellSize);
            var (right, bottom) = (left + (building.Columns * Land.CellSize), top + (building.Rows * Land.CellSize));
            return building.Turn switch
            {
                0 => to with { Z = Math.Max(to.Z, Math.Min(from.Z, top + Rock)) },
                1 => to with { X = Math.Min(to.X, Math.Max(from.X, right - Rock)) },
                2 => to with { Z = Math.Min(to.Z, Math.Max(from.Z, bottom - Rock)) },
                _ => to with { X = Math.Max(to.X, Math.Min(from.X, left + Rock)) },
            };
        }
        return to;
    }

    // The rock shows with the first work.
    private static bool IsOnlyPlanned(World world, Entity building) => world.Has<Site>(building) && Construction.Progress(world, building) <= 0;

    // The body slides around a trunk. Someone who already stands in one can only go out.
    private static Position AroundTrees(World world, Ways ways, Position from, Position to)
    {
        foreach (var (entity, size) in Trunks(world))
        {
            var trunk = world.Get<Position>(entity);
            long dx = to.X - trunk.X;
            long dz = to.Z - trunk.Z;
            var wide = Trunk * size / 1000;
            if (Math.Abs(dx) >= wide || Math.Abs(dz) >= wide)
            {
                continue;
            }
            long oldX = from.X - trunk.X;
            long oldZ = from.Z - trunk.Z;
            var least = Math.Min(wide, WholeMath.Root((oldX * oldX) + (oldZ * oldZ)));
            var apart = WholeMath.Root((dx * dx) + (dz * dz));
            if (apart < least)
            {
                var round = apart == 0 ? from : new Position(trunk.X + (int)(dx * least / apart), trunk.Z + (int)(dz * least / apart));
                return IsFree(world, ways, from, round) ? round : from;
            }
        }
        return to;
    }

    /// <summary>A body can stand here and touches no wall.</summary>
    public static bool HasRoom(World world, Ways ways, Position at)
    {
        for (var i = 0; i < 4; i++)
        {
            if (ways.Cost(world, Cell.Of(new(at.X + (i % 2 == 0 ? -Girth : Girth), at.Z + (i < 2 ? -Girth : Girth)))) <= 0)
            {
                return false;
            }
        }
        return true;
    }

    private static IEnumerable<(Entity Entity, int Size)> Trunks(World world) =>
        world.All<Tree>().Select(item => (item.Entity, item.Component.SizePermille))
            .Concat(world.All<Stump>().Where(item => item.Component.Stands(world.Now)).Select(item => (item.Entity, item.Component.SizePermille)));

    /// <summary>One tick of the way. It is false at the end, or at a wall.</summary>
    internal static bool Go(World world, Ways ways, Entity person, Position to, bool seesTrees)
    {
        var from = world.Get<Position>(person);
        var pace = Pace(world, ways, person, from);
        long dx = to.X - from.X;
        long dz = to.Z - from.Z;
        var length = WholeMath.Root((dx * dx) + (dz * dz));
        var next = length <= pace ? to : new(from.X + (int)(dx * pace / length), from.Z + (int)(dz * pace / length));
        var place = Slide(world, ways, person, from, next, seesTrees);
        world.Set(person, place);
        return place != to && place != from;
    }

    private static Land Placement(World world) => Buildings.Placement.TheLand(world);

    // The whole step, or the part of it up to the wall.
    private static int Along(int from, int to, Func<int, bool> isFree)
    {
        if (to == from || isFree(to))
        {
            return to;
        }
        var edge = to > from
            ? (((from + Girth) / Land.CellSize) + 1) * Land.CellSize - Girth - 1
            : ((from - Girth) / Land.CellSize * Land.CellSize) + Girth;
        var isOnTheWay = to > from ? edge > from && edge < to : edge < from && edge > to;
        return isOnTheWay && isFree(edge) ? edge : from;
    }

    // The middle of the body and its four corners. A corner that is already behind a wall does not count: a person can
    // stand very near to one when the player takes the body.
    private static bool IsFree(World world, Ways ways, Position from, Position to)
    {
        var cell = Cell.Of(to);
        if (!ways.IsOpen(world, Cell.Of(from), cell))
        {
            return false;
        }
        for (var i = 0; i < 4; i++)
        {
            var (x, z) = (i % 2 == 0 ? -Girth : Girth, i < 2 ? -Girth : Girth);
            var corner = Cell.Of(new(to.X + x, to.Z + z));
            if (corner != Cell.Of(new(from.X + x, from.Z + z)) && !ways.IsOpen(world, cell, corner))
            {
                return false;
            }
        }
        return true;
    }
}
