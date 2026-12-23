using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;

namespace Terra.Sim.Work;

/// <summary>The trees that the people of a wood camp can cut.</summary>
internal sealed class Woods(Ways ways)
{
    /// <summary>A woodcutter goes this far from the camp, in the cost of the way: 10 for each cell.</summary>
    public const int Farthest = 500;

    private readonly TreeMap _trees = new();

    /// <summary>A tree is still near enough. A new tree needs years, so a camp without one needs another place.</summary>
    public bool HasTree(World world, Building camp)
    {
        var door = camp.Entrance;
        return _trees.Read(world).Any(tree => MayReach(tree.Cell, door) && ways.Distance(world, tree.Cell, door) <= Farthest);
    }

    public bool CanWalk(World world, Cell from, Cell to) => ways.CanReach(world, from, to);

    /// <summary>A fast look before the real way: no way is shorter than the straight line.</summary>
    public static bool MayReach(Cell tree, Cell door) =>
        10 * Math.Max(Math.Abs(tree.C - door.C), Math.Abs(tree.R - door.R)) <= Farthest;
}
