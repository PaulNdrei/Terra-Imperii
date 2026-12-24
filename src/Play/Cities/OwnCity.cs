using Terra.Sim.Cities;
using Terra.Sim.Core;

namespace Terra.Play.Cities;

/// <summary>
/// The player has the first city. The screen reads its people, buildings and goods here, and never from
/// <c>world.All</c>, because that also gives the things of a neighbor.
/// </summary>
public static class OwnCity
{
    public static IReadOnlyList<(Entity Entity, T Component)> Ours<T>(this World world)
        where T : class => Ownership.All<T>(world, Ownership.FirstCity);

    public static bool IsForeign(this World world, int thing) => Ownership.Of(world, new(thing)) != Ownership.FirstCity;

    /// <summary>It belongs to another city on the map. A traveller belongs to none.</summary>
    public static bool IsOfNeighbor(this World world, int thing) => world.CityName(thing).Length > 0;

    /// <summary>The name of the city that owns the thing, or an empty text for our own.</summary>
    public static string CityName(this World world, int thing) =>
        world.TryGet<City>(new(Ownership.Of(world, new(thing))), out var city) ? city.Name : "";
}
