using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Farming;
using Terra.Sim.Living;
using Terra.Sim.Terrain;

namespace Terra.Sim.Cities;

/// <summary>
/// Another city on the map. It is an entity, and its number is the number of the city. The first city, the one of the
/// player, has the number 0 and no entity.
/// </summary>
/// <param name="Name">A proper name, the same in each language.</param>
/// <param name="Middle">The place where it started.</param>
public sealed record City(string Name, Position Middle);

/// <summary>The city of a person, a building or goods on the ground. A thing without it belongs to the first city.</summary>
public sealed record Owner(int City);

/// <summary>Who owns what. Each rule about the people or the goods of a city reads them here, and not from the world.</summary>
public static class Ownership
{
    public const int FirstCity = 0;

    /// <summary>The numbers of all cities.</summary>
    public static IReadOnlyList<int> Cities(World world) => [FirstCity, .. world.All<City>().Select(item => item.Entity.Id)];

    /// <summary>The city that owns the thing. The field of a farm belongs to the farm.</summary>
    public static int Of(World world, Entity thing) =>
        world.TryGet<Owner>(world.TryGet<Plot>(thing, out var plot) ? new(plot.Farm) : thing, out var owner) ? owner.City : FirstCity;

    /// <summary>Every thing of one city with the component, in number order.</summary>
    public static IReadOnlyList<(Entity Entity, T Component)> All<T>(World world, int city)
        where T : class
    {
        var all = world.All<T>();
        if (world.All<Owner>().Count == 0)
        {
            return city == FirstCity ? all : [];
        }
        // The rules ask this some hundred times in a tick. A list that grows copies itself again and again.
        List<(Entity, T)> own = new(all.Count);
        foreach (var item in all)
        {
            if (Of(world, item.Entity) == city)
            {
                own.Add(item);
            }
        }
        return own;
    }

    /// <summary>Somebody lives there. A city with only empty houses thinks nothing and does nothing.</summary>
    public static bool HasPeople(World world, int city) => All<Needs>(world, city).Count > 0;

    public static Position Middle(World world, int city) =>
        city == FirstCity ? Placement.TheLand(world).Start : world.Get<City>(new(city)).Middle;

    internal static void Give(World world, Entity thing, int city)
    {
        if (city != FirstCity)
        {
            world.Set(thing, new Owner(city));
        }
    }
}
