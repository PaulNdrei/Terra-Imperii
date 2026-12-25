using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Terrain;

namespace Terra.Sim.Paths;

/// <summary>The true walls of the buildings that stand aslant. The search for a way knows only closed cells.</summary>
public sealed partial class Ways
{
    /// <summary>Feet go through a door, and wheels never do.</summary>
    internal bool HasDoors => travel == Travel.Feet;

    /// <summary>
    /// A building stands aslant, so a wall can be anywhere in a cell. It comes from the last map, so ask it after a question
    /// about the way.
    /// </summary>
    internal bool HasSlants => _map.HasSlants;

    /// <summary>The slanted buildings whose wall can be near to a place in this cell.</summary>
    internal ReadOnlySpan<Building> Walls(World world, Cell cell)
    {
        Refresh(world);
        return _map.Walls(_map.Index(cell));
    }

    /// <summary>
    /// The same as <see cref="IsOpen"/> for a body that comes to the true wall: a cell that a slanted wall cuts is open. Ask
    /// the wall too.
    /// </summary>
    internal bool IsOpenToWalls(World world, Cell from, Cell to, bool swims)
    {
        Refresh(world);
        var (here, there) = (_map.Index(from), _map.Index(to));
        return (_map.IsSoft(here) || _map.IsSoft(there)) && (_map.IsSoft(here) || _map[here] > 0) && (_map.IsSoft(there) || _map[there] > 0)
            ? true
            : IsOpen(world, from, to, swims);
    }

    /// <summary>A body can stand in this cell, when it does not touch the wall.</summary>
    internal bool HasGround(World world, Cell cell)
    {
        Refresh(world);
        return _map[_map.Index(cell)] > 0 || _map.IsSoft(_map.Index(cell));
    }

    /// <summary>The place itself, or the nearest one with some air to a slanted wall. A place inside stays.</summary>
    internal Position KeepOff(World world, Position at, int air)
    {
        foreach (var building in Walls(world, Cell.Of(at)))
        {
            at = building.Holds(at) ? at : building.Walls.Clear(at, air);
        }
        return at;
    }

    // Somebody outside can stand in a cell that belongs to the house, because the wall cuts it. The way out of the house is
    // not the way of this person.
    private int WayOut(World world, Entity person, int cell)
    {
        var exit = _map.WayOut(cell);
        if (exit == cell || !_map.IsSoft(cell) || !world.TryGet<Position>(person, out var at) || Cell.Of(at) != _map.At(cell))
        {
            return exit;
        }
        foreach (var building in _map.Walls(cell))
        {
            if (building.Holds(at) || (building.Covers(_map.At(cell)) && _map.At(exit) == building.Entrance))
            {
                return exit;
            }
        }
        return _map.Nearest(cell, at);
    }
}
