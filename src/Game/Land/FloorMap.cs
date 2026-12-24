using Terra.Sim.Buildings;
using Terra.Sim.Terrain;
using SimLand = Terra.Sim.Terrain.Land;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Land;

/// <summary>The floors over the ground on which people can walk now, such as the one of a ready bridge.</summary>
internal sealed class FloorMap(SimWorld world, SimLand land)
{
    private readonly Dictionary<Cell, Building> _floors = [];
    private (long, long, long) _seen = (-1, -1, -1);

    /// <summary>The height of the floor at a place, in metres, or null where people walk on the ground.</summary>
    public float? HeightAt(float x, float z)
    {
        var now = (world.Revision<Building>(), world.Revision<Site>(), world.Revision<Barred>());
        if (now != _seen)
        {
            _seen = now;
            _floors.Clear();
            foreach (var (entity, building) in world.All<Building>())
            {
                if (building.Kind.Deck != null && !world.Has<Site>(entity) && !world.Has<Barred>(entity))
                {
                    foreach (var cell in building.Cells())
                    {
                        _floors[cell] = building;
                    }
                }
            }
        }
        return _floors.Count > 0 && x >= 0 && z >= 0 && _floors.TryGetValue(new((int)(x / 2), (int)(z / 2)), out var floor)
            ? HeightOn(land, floor, x, z)
            : null;
    }

    /// <summary>The height of this floor, in metres. Beside it, the nearest part of the floor counts.</summary>
    public static float HeightOn(SimLand land, Building floor, float x, float z) =>
        Floors.HeightAt(land, floor, (int)MathF.Round(x * 1000), (int)MathF.Round(z * 1000)) / 1000f;
}
