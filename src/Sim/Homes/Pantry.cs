using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Living;

namespace Terra.Sim.Homes;

/// <summary>The food and the wood of the homes, and the food of the whole city.</summary>
public static class Pantry
{
    /// <summary>The logs for one winter.</summary>
    public const int WinterLogs = 6;

    /// <summary>The logs that a home burns in one day of winter, with some to spare.</summary>
    public const int LogsPerWinterDay = 5;

    /// <summary>The most units that a home keeps: food for one day, and wood from autumn to the end of winter.</summary>
    internal static int Limit(Household household, Good good, long now) => good switch
    {
        Good.Bread => household.People * Needs.FoodPerDay / Needs.FoodIn(Good.Bread),
        Good.Grain => household.EatsGrain ? household.People + 1 : 0,
        Good.Wood => Clock.SeasonOf(now) >= Season.Autumn ? WinterLogs : 0,
        _ => 0,
    };

    /// <summary>Carriers come when half is gone. Else somebody walks through the village for each loaf.</summary>
    internal static bool Wants(Household household, Good good, int held, long now)
    {
        var limit = Limit(household, good, now);
        return limit > 0 && (good == Good.Wood ? held < limit : held <= limit / 2);
    }

    /// <summary>How much louder than other needs a home calls, in the cost of a way.</summary>
    internal static int Hurry(World world, Entity home, Good good)
    {
        if (!world.TryGet<Household>(home, out var household))
        {
            return 0;
        }
        var held = world.Get<Stock>(home).Held;
        return good == Good.Wood
            ? (held[Good.Wood] < WinterLogs / 2 ? 800 : 200)
            : held[Good.Bread] + held[Good.Grain] < household.People ? 600 : 0;
    }

    /// <summary>The own home, if it has room for these goods.</summary>
    internal static Entity? OwnHome(World world, Entity person, Good good) =>
        world.TryGet<Resident>(person, out var resident) && world.Has<Household>(new(resident.Home))
            && Storage.Room(world, new(resident.Home), good) > 0
                ? new Entity(resident.Home)
                : null;

    /// <summary>
    /// For how long the food of the city lasts, in hundredths of a day. The meals that people already ate count too:
    /// else the number jumps each evening.
    /// </summary>
    public static int FoodDays(World world, int guests = 0)
    {
        var need = guests * Needs.FoodPerDay;
        var food = Food(world);
        foreach (var (person, needs) in world.All<Needs>())
        {
            food += needs.Food;
            var isAdult = Body.IsAdult(world.Get<Citizen>(person), world.Now);
            need += isAdult ? Needs.FoodPerDay : Needs.FoodPerDay * 3 / 5;
        }
        return need == 0 ? 0 : (int)Math.Min(100_000, food * 100L / need);
    }

    /// <summary>For how many days of winter the wood lasts, in hundredths of a day.</summary>
    public static int FuelDays(World world)
    {
        var need = world.All<Household>().Count * LogsPerWinterDay;
        return need == 0 ? 0 : Math.Min(100_000, Wood(world) * 100 / need);
    }

    /// <summary>All the wood that can go into a fire.</summary>
    public static int Wood(World world) => Count(world, Good.Wood);

    private static long Food(World world) =>
        ((long)Count(world, Good.Bread) * Needs.FoodIn(Good.Bread)) + ((long)Count(world, Good.Grain) * Needs.FoodIn(Good.Grain));

    private static int Count(World world, Good good)
    {
        var all = 0;
        foreach (var (entity, stock) in world.All<Stock>())
        {
            // The logs of a site are already walls, and the grain in a mill is on its way to be bread.
            all += world.Has<Site>(entity) ? 0 : stock.Held[good];
        }
        foreach (var (_, pile) in world.All<Pile>())
        {
            all += pile.Good == good ? pile.Amount : 0;
        }
        foreach (var (_, hands) in world.All<Hands>())
        {
            all += hands.Holds(good);
        }
        return all;
    }
}
