using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Farming;
using Terra.Sim.Goods;
using Terra.Sim.Terrain;

namespace Terra.Sim.Sight;

/// <summary>
/// The one question about what somebody knows: "does this viewer see, remember or not know this?" The viewer is the
/// number of a city, or of a person who travels. All rules, the screen and the computer players ask it here.
/// </summary>
public static class Sights
{
    public static View Of(World world, int viewer, Position place)
    {
        var vision = Vision.Of(world);
        if (vision.IsAbsolute)
        {
            return View.Seen;
        }
        var map = MapOf(world, viewer);
        var isLooked = map?.LastLook(place, world.Now) != null;
        return isLooked && (!vision.HasFog || map!.Sees(place)) ? View.Seen
            : isLooked || vision.IsMapKnown ? View.Remembered
            : View.Unknown;
    }

    /// <summary>
    /// The same for a thing. A city always knows its own people, buildings, goods and graves. The trees and the rocks are a part of the
    /// land. A remembered building can be gone: <see cref="Remembered"/> says how it was. People and goods of others
    /// out of sight are unknown.
    /// </summary>
    public static View Of(World world, int viewer, Entity thing)
    {
        if (world.TryGet<Plot>(thing, out var plot))
        {
            return Of(world, viewer, new Entity(plot.Farm));
        }
        if (!world.TryGet<Position>(thing, out var at))
        {
            return Find(world, viewer, thing) is { } gone && Of(world, viewer, gone.Building.Middle) != View.Seen ? View.Remembered : View.Unknown;
        }
        var isBuilding = world.Has<Building>(thing);
        if ((isBuilding || world.Has<Citizen>(thing) || world.Has<Pile>(thing) || world.Has<Lives.Grave>(thing)) && Ownership.Of(world, thing) == viewer)
        {
            return View.Seen;
        }
        var place = Of(world, viewer, at);
        return place == View.Seen || world.Has<Tree>(thing) || world.Has<StoneOutcrop>(thing) ? place
            : isBuilding && Find(world, viewer, thing) != null ? View.Remembered
            : View.Unknown;
    }

    /// <summary>The tick of the last look at the place, or null if the viewer never saw it. So the screen can say how old the news is.</summary>
    public static long? LastLook(World world, int viewer, Position place) =>
        Vision.Of(world).IsAbsolute ? world.Now : MapOf(world, viewer)?.LastLook(place, world.Now);

    /// <summary>
    /// The buildings of others, as they were at the last look. Without fog there are none, because nobody needs a memory:
    /// read the world, and ask <see cref="Of(World, int, Entity)"/>.
    /// </summary>
    public static IReadOnlyList<KnownBuilding> Remembered(World world, int viewer) =>
        Vision.Of(world).HasFog && MapOf(world, viewer) is { } map ? map.Buildings : [];

    /// <summary>The viewer knows where the other city lives.</summary>
    public static bool Knows(World world, int viewer, int city)
    {
        var vision = Vision.Of(world);
        return viewer == city || vision.IsAbsolute || (vision.HasFog
            ? Remembered(world, viewer).Any(item => item.City == city)
            : Ownership.All<Building>(world, city).Any(item => Of(world, viewer, item.Entity) == View.Seen));
    }

    /// <summary>The thing is there, but the city knows nothing about it. So nobody can go to it by order.</summary>
    internal static bool IsHidden(World world, int city, int thing) =>
        world.Has<Position>(new(thing)) && Of(world, city, new Entity(thing)) == View.Unknown;

    internal static bool IsUnknown(World world, int city, Cell cell) =>
        !Vision.Of(world).IsMapKnown && Of(world, city, cell.Center) == View.Unknown;

    /// <summary>Gives a new game its choice, and each city its first look.</summary>
    internal static void Begin(World world, Vision vision)
    {
        if (!vision.IsAbsolute)
        {
            world.Set(world.All<Land>()[0].Entity, vision);
            new SightSystem().LookAll(world);
        }
    }

    /// <summary>The save of another person can hold a map of another size.</summary>
    public static bool IsWhole(World world) =>
        world.All<SightMap>().All(item => item.Component.IsWhole(world.All<Land>()[0].Component));

    /// <summary>The first city has no entity, so its map is on the land.</summary>
    internal static Entity Holder(World world, int viewer) =>
        viewer == Ownership.FirstCity ? world.All<Land>()[0].Entity : new(viewer);

    private static SightMap? MapOf(World world, int viewer) =>
        world.TryGet<SightMap>(Holder(world, viewer), out var map) ? map : null;

    private static KnownBuilding? Find(World world, int viewer, Entity thing) =>
        Remembered(world, viewer).FirstOrDefault(item => item.Id == thing.Id);
}
