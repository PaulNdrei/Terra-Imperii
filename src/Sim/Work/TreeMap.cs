using Terra.Sim.Core;
using Terra.Sim.Terrain;

namespace Terra.Sim.Work;

/// <summary>The cell of each tree. It is a cache: it reads the trees again when one falls or grows.</summary>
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
            (_world, _seen) = (world, now);
            _trees = [.. world.All<Tree>().Select(item => (item.Entity, Cell.Of(world.Get<Position>(item.Entity))))];
        }
        return _trees;
    }
}
