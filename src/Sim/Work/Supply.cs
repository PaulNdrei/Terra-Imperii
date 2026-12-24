using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Terrain;

namespace Terra.Sim.Work;

/// <summary>What a city has of a thing, against what it needs.</summary>
public enum SupplyLevel : byte
{
    Low,
    Fine,

    /// <summary>More would only lie around.</summary>
    Plenty,
}

/// <summary>
/// What the city has enough of, and what it lacks. The work follows it: people go first to what is short, and nobody
/// cuts a tree for a log that nobody needs.
/// </summary>
public static class Supply
{
    /// <summary>The logs that stay for the next buildings.</summary>
    private const int SpareLogs = 40;

    /// <summary>The stones for the next buildings. Each home adds one more, because a larger city builds more.</summary>
    private const int SpareStones = 40;

    /// <summary>Below one part of so many of its goal, a city has too little wood in any season.</summary>
    private const int LowShare = 3;

    /// <summary>In hundredths of a day. A little more than the notice, so that the farmers come before the hunger.</summary>
    private const int LittleFood = 300;
    private const int MuchFood = 800;

    /// <summary>How the city stands with what these workplaces make. All others, such as a school or a weaver, are always fine: they get their first person early.</summary>
    public static SupplyLevel Of(World world, int city, BuildingType type) => type switch
    {
        BuildingType.WoodCamp => OfWood(world, city),
        BuildingType.Quarry => OfStone(world, city),
        _ when type == BuildingType.Well || MakesFood(world, city, type) => OfFood(world, city, type),
        _ => SupplyLevel.Fine,
    };

    /// <summary>It is a step between the field and the meal of these people.</summary>
    public static bool MakesFood(World world, int city, BuildingType type) => Culture.PeopleOf(world, city).FoodChain.Contains(type);

    /// <summary>What a city wants to have of wood or stone when each site has its goods, without a choice of the player.</summary>
    public static int Usual(World world, int city, Good good)
    {
        var homes = Ownership.All<Household>(world, city).Count;
        return good == Good.Wood ? (homes * Pantry.LogsPerWinterDay) + SpareLogs : homes + SpareStones;
    }

    /// <summary>The same, with the choice of the player.</summary>
    public static int Goal(World world, int city, Good good) =>
        Efforts.Of(world, city, good == Good.Wood ? BuildingType.WoodCamp : BuildingType.Quarry) switch
        {
            Effort.More => Usual(world, city, good) * 2,
            Effort.Less => Usual(world, city, good) / 2,
            _ => Usual(world, city, good),
        };

    /// <summary>The units that stay when each site has what it needs. It is below zero when a site has to wait.</summary>
    public static int Spare(World world, int city, Good good) =>
        Pantry.Count(world, city, good) - Ownership.All<Site>(world, city).Sum(item => Storage.Room(world, item.Entity, good));

    private static SupplyLevel OfWood(World world, int city)
    {
        var (spare, goal) = (Spare(world, city, Good.Wood), Goal(world, city, Good.Wood));
        return spare + Falling(world, city) >= goal || (spare > 0 && HasNoRoom(world, city, Good.Wood)) ? SupplyLevel.Plenty
            : spare < goal / LowShare || (Clock.SeasonOf(world.Now) >= Season.Autumn && Pantry.MissingFuel(world, city) > 0) ? SupplyLevel.Low
            : SupplyLevel.Fine;
    }

    // The trees that somebody already goes to cut. Without them, each of ten cutters brings four logs too many.
    private static int Falling(World world, int city) => Ownership.All<Errand>(world, city)
        .Sum(item => item.Component.Kind == ErrandKind.Chop && world.TryGet<Tree>(new(item.Component.To), out var tree) ? Timber.Logs(tree) : 0);

    private static SupplyLevel OfStone(World world, int city)
    {
        var spare = Spare(world, city, Good.Stone);
        return spare < 0 ? SupplyLevel.Low : spare >= Goal(world, city, Good.Stone) ? SupplyLevel.Plenty : SupplyLevel.Fine;
    }

    private static SupplyLevel OfFood(World world, int city, BuildingType type)
    {
        var days = Pantry.FoodDays(world, 0, city);
        return days < LittleFood ? SupplyLevel.Low : days < MuchFood || Efforts.Of(world, city, type) == Effort.More ? SupplyLevel.Fine : SupplyLevel.Plenty;
    }

    // Whatever comes now stays in the open field. A city without a store has no shelf that could be full.
    private static bool HasNoRoom(World world, int city, Good good)
    {
        var (hasStore, room) = (false, 0);
        foreach (var (store, _) in Ownership.All<Building>(world, city))
        {
            if (Storage.IsStore(world, store))
            {
                (hasStore, room) = (true, room + Storage.Room(world, store, good));
            }
        }
        return hasStore && Ownership.All<Pile>(world, city).Sum(item => item.Component.Good == good ? item.Component.Amount : 0) >= room;
    }
}
