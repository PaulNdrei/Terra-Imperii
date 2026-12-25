using System.Runtime.CompilerServices;
using Terra.Play.Civilizations;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Work;

namespace Terra.Play.Pets;

/// <summary>
/// Which family has which pet. It follows only from the numbers of the people, so two computers agree and no save needs it.
/// A pet belongs to a family and not to a house: it stays the same after a move, a birth or a death.
/// </summary>
public static class PetList
{
    private static readonly ConditionalWeakTable<World, Last> Known = [];

    /// <summary>The pets of the world at this moment. Many parts of a picture ask for them, so it counts only once in a tick.</summary>
    public static IReadOnlyList<Pet> Of(World world)
    {
        if (!Known.TryGetValue(world, out var last) || last.At != (world.Now, world.Revision<Citizen>(), world.Revision<Resident>()))
        {
            Known.AddOrUpdate(world, last = new((world.Now, world.Revision<Citizen>(), world.Revision<Resident>()), Find(world)));
        }
        return last.Pets;
    }

    private static IReadOnlyList<Pet> Find(World world) => Of(world, city => CivilizationKinds.Of(Culture.Of(world, city)).Pets);

    /// <param name="world">The world of the picture.</param>
    /// <param name="books">The pets of the people of a city.</param>
    public static IReadOnlyList<Pet> Of(World world, Func<int, PetBook> books)
    {
        var families = new SortedDictionary<int, Unit>();
        foreach (var (person, _) in world.All<Citizen>())
        {
            var home = world.TryGet<Resident>(person, out var resident) ? resident.Home : 0;
            if (home == 0 && !world.Has<Leaving>(person) && !world.Has<Needs>(person))
            {
                // A traveller is no family of a city.
                continue;
            }
            var key = KeyOf(world, person);
            if (!families.TryGetValue(key, out var family))
            {
                families[key] = family = new(Ownership.Of(world, person), []);
            }
            family.People.Add(person);
            family.Home = family.Home == 0 ? home : family.Home;
        }
        List<Pet> pets = [];
        HashSet<int> homes = [];
        HashSet<int> cities = [];
        foreach (var (key, family) in families)
        {
            // In a home with two families, the first one decides.
            var isFirst = cities.Add(family.City);
            if (family.Home != 0 && !homes.Add(family.Home))
            {
                continue;
            }
            var book = books(family.City);
            if (book.Kinds.Count > 0 && (isFirst || Lot(key, 1) % 100 < book.InHundred))
            {
                var kind = isFirst ? book.Kinds[0].Kind : KindOf(book, Lot(key, 2));
                var names = book.Names[kind];
                pets.Add(new(-key, kind, names[Lot(key, 3) % names.Count], family.City, family.Home, family.People, Lot(key, 4)));
            }
        }
        return pets;
    }

    /// <summary>The pet with this number, or null when it is gone.</summary>
    public static Pet? Find(World world, int id) => id >= 0 ? null : Of(world).FirstOrDefault(pet => pet.Id == id);

    /// <summary>The pet of this home, or null.</summary>
    public static Pet? AtHome(World world, int home) => home == 0 ? null : Of(world).FirstOrDefault(pet => pet.Home == home);

    /// <summary>The pet of the family of this person, or null.</summary>
    public static Pet? With(World world, int person) => Of(world).FirstOrDefault(pet => pet.Owners.Contains(new(person)));

    // The smaller number of the couple. A dead relative keeps the number, so a widow and the orphans keep their pet.
    private static int KeyOf(World world, Entity person)
    {
        var family = Family.Of(world, person);
        return family.Partner != 0 ? Math.Min(person.Id, family.Partner)
            : family.Mother != 0 && family.Father != 0 ? Math.Min(family.Mother, family.Father)
            : family.Mother + family.Father is var parent and > 0 ? parent : person.Id;
    }

    private static PetKind KindOf(PetBook book, int lot)
    {
        var left = lot % book.Kinds.Sum(item => item.Share);
        foreach (var (kind, share) in book.Kinds)
        {
            left -= share;
            if (left < 0)
            {
                return kind;
            }
        }
        return book.Kinds[^1].Kind;
    }

    // The same number on each computer, and with no pattern from one family to the next one.
    internal static int Lot(int key, int salt)
    {
        var mixed = unchecked(((uint)key * 0x9E37_79B1) ^ ((uint)salt * 0x85EB_CA77));
        mixed = unchecked((mixed ^ (mixed >> 15)) * 0x2C1B_3C6D);
        mixed = unchecked((mixed ^ (mixed >> 12)) * 0x297A_2D39);
        return (int)((mixed ^ (mixed >> 15)) & 0x7FFF_FFFF);
    }

    private sealed record Last((long, long, long) At, IReadOnlyList<Pet> Pets);

    private sealed class Unit(int city, List<Entity> people)
    {
        public int City => city;

        public List<Entity> People => people;

        public int Home { get; set; }
    }
}
