using Terra.Sim.Actions;
using Terra.Sim.Core;
using Terra.Sim.Terrain;

namespace Terra.Sim.Work;

/// <summary>The cell from which people cut each tree. It is a cache: it reads the trees again when one falls or grows.</summary>
internal sealed class TreeMap
{
    private (Entity Tree, Cell Cell)[] _trees = [];
    private World? _world;
    private long _seen;

    public (Entity Tree, Cell Cell)[] Read(World world)
    {
        var now = world.Revision<Tree>();
        if (_world != world || _seen != now)
        {
            var known = _world == world ? _trees : [];
            (_world, _seen) = (world, now);
            _trees = Join(world, known);
        }
        return _trees;
    }

    // A tree never moves, so only a new one needs a look at the land. Both lists are in the order of the numbers.
    private static (Entity, Cell)[] Join(World world, (Entity Tree, Cell Cell)[] known)
    {
        var all = world.All<Tree>();
        var trees = new (Entity, Cell)[all.Count];
        var next = 0;
        for (var i = 0; i < trees.Length; i++)
        {
            var tree = all[i].Entity;
            while (next < known.Length && known[next].Tree.Id < tree.Id)
            {
                next++;
            }
            trees[i] = next < known.Length && known[next].Tree == tree ? known[next] : (tree, Reach.Goal(world, tree));
        }
        return trees;
    }
}
