using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Terrain;

namespace Terra.Sim.Tests.Living;

// People with needs. A person of SmallTown alone has none, so the tests of the work stay small.
internal static class Settlers
{
    public const int Day = Calendar.TicksPerDay;

    /// <summary>An adult with needs. By default, all of them are served.</summary>
    public static Entity Settler(this SmallTown town, int c, int r, int age = 25, Needs? needs = null, Sex sex = Sex.Female)
    {
        var person = town.Person(c, r, age);
        town.World.Set(person, town.World.Get<Citizen>(person) with { Sex = sex });
        town.World.Set(person, needs ?? Needs.Fresh);
        return person;
    }

    public static (Entity Woman, Entity Man) Couple(this SmallTown town, int c, int r, int age = 25)
    {
        var (woman, man) = (town.Settler(c, r, age), town.Settler(c + 1, r, age, sex: Sex.Male));
        town.World.Set(woman, new Family(man.Id, 0, 0));
        town.World.Set(man, new Family(woman.Id, 0, 0));
        return (woman, man);
    }

    public static Entity Child(this SmallTown town, int c, int r, int age, (Entity Woman, Entity Man) parents)
    {
        var child = town.Settler(c, r, age);
        town.World.Set(child, new Family(0, parents.Woman.Id, parents.Man.Id));
        return child;
    }

    public static Needs NeedsOf(this SmallTown town, Entity person) => town.World.Get<Needs>(person);

    public static int HomeOf(this SmallTown town, Entity person) =>
        town.World.TryGet<Resident>(person, out var resident) ? resident.Home : 0;

    /// <summary>Lets the time pass with nobody to act, so that a test can start at any hour. It is fast.</summary>
    public static void WaitUntil(this SmallTown town, long tick)
    {
        while (town.World.Now < tick)
        {
            town.World.Tick();
        }
    }

    /// <summary>A small village with a store, a well and homes. The food is for some days.</summary>
    public static (SmallTown Town, Entity Store) Hamlet(int huts, int couples, params (Good, int)[] goods)
    {
        var town = new SmallTown();
        var store = town.Building(BuildingType.Store, 30, 30, 0, goods);
        town.Building(BuildingType.Well, 36, 31);
        for (var i = 0; i < huts; i++)
        {
            town.Building(BuildingType.Hut, 22 + (i % 5 * 5), 38 + (i / 5 * 6), 2);
        }
        for (var i = 0; i < couples; i++)
        {
            town.Couple(28 + (i * 2), 35);
        }
        return (town, store);
    }

    public static int People(this SmallTown town) => town.World.All<Needs>().Count;

    public static bool IsIn(this SmallTown town, Entity person, int building) =>
        town.World.Get<Building>(new(building)).Covers(Cell.Of(town.World.Get<Position>(person)));
}
