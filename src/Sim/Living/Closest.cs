using Terra.Sim.Core;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;

namespace Terra.Sim.Living;

/// <summary>
/// Finds the place with the shortest walk. A straight line is not enough: a well on the other side of the river looks
/// near, and the person dies of thirst on the way. The real way is exact but costs more, so only the few places with
/// the shortest straight line compete.
/// </summary>
internal struct Closest(World world, Ways ways, Cell from)
{
    private (Entity Place, Cell At, int Apart)? _first;
    private (Entity Place, Cell At, int Apart)? _second;

    public void See(Entity place, Cell at)
    {
        var apart = Math.Max(Math.Abs(at.C - from.C), Math.Abs(at.R - from.R));
        if ((_second is { } second && apart >= second.Apart) || !ways.CanReach(world, from, at))
        {
            return;
        }
        if (_first is { } first && apart >= first.Apart)
        {
            _second = (place, at, apart);
            return;
        }
        (_second, _first) = (_first, (place, at, apart));
    }

    /// <summary>The best place and the cost of the way: 10 for each cell of flat grass.</summary>
    public readonly (Entity Place, Cell At, int Cost)? Best()
    {
        if (_first is not { } first)
        {
            return null;
        }
        var cost = ways.Distance(world, from, first.At);
        // The straight line is the least possible cost on a road, so a farther place often cannot win.
        if (_second is { } second && second.Apart * 6 < cost)
        {
            var other = ways.Distance(world, from, second.At);
            if (other < cost)
            {
                return (second.Place, second.At, other);
            }
        }
        return (first.Place, first.At, cost);
    }
}
