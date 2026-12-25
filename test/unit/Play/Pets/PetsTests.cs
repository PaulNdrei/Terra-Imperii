using Terra.Play.Civilizations;
using Terra.Play.Pets;
using Terra.Sim;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Homes;
using Terra.Sim.Terrain;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Play.Tests.Pets;

/// <summary>Which family has which pet. The rules do not know it, so it must follow from the world alone.</summary>
public sealed class PetsTests
{
    private static World Game(ulong land = 12, Civilization people = Civilization.Rome) =>
        NewGame.Create(GameChoices.Land(land) with { People = people }, GameRules.Systems());

    // Many families, each with one home. The numbers of the homes are high, so they are never the ones of the people.
    private static World Town(int families)
    {
        var world = new World(1, []);
        for (var i = 0; i < families; i++)
        {
            Family(world, 100_000 + i);
        }
        return world;
    }

    private static (Entity Mother, Entity Father, Entity Child) Family(World world, int home)
    {
        var (mother, father, child) = (Person(world, Sex.Female, home), Person(world, Sex.Male, home), Person(world, Sex.Male, home));
        world.Set(mother, new Family(father.Id, 0, 0));
        world.Set(father, new Family(mother.Id, 0, 0));
        world.Set(child, new Family(0, mother.Id, father.Id));
        return (mother, father, child);
    }

    private static Entity Person(World world, Sex sex, int home)
    {
        var person = world.Create();
        world.Set(person, new Citizen(sex, 0, 50, 50, 50));
        world.Set(person, new Position(0, 0));
        world.Set(person, new Resident(home));
        return person;
    }

    [Theory]
    [InlineData(Civilization.Rome, PetKind.WatchDog)]
    [InlineData(Civilization.Egypt, PetKind.Cat)]
    public void The_first_family_of_a_new_city_has_the_pet_of_its_people(Civilization people, PetKind kind)
    {
        foreach (var land in (ulong[])[1, 2, 12])
        {
            var world = Game(land, people);
            for (var i = 0; i < 200; i++)
            {
                world.Tick();
            }
            var pets = PetList.Of(world);
            Assert.Contains(pets, pet => pet.Kind == kind && pet.Home != 0 && pet.Owners.Count > 2);
        }
    }

    [Fact]
    public void Two_computers_see_the_same_pets()
    {
        var (one, other) = (Game(), Game());
        for (var i = 0; i < 200; i++)
        {
            one.Tick();
            other.Tick();
        }
        Assert.Equal(PetList.Of(one).Select(Facts), PetList.Of(other).Select(Facts));
        static (int, PetKind, string, int) Facts(Pet pet) => (pet.Id, pet.Kind, pet.Name, pet.Home);
    }

    [Fact]
    public void About_one_home_in_three_has_a_pet_and_no_home_has_two()
    {
        var pets = PetList.Of(Town(300));
        Assert.InRange(pets.Count, 70, 130);
        Assert.Equal(pets.Count, pets.Select(pet => pet.Home).Distinct().Count());
        Assert.Equal(pets.Count, pets.Select(pet => pet.Id).Distinct().Count());
    }

    [Fact]
    public void The_number_of_a_pet_is_never_the_number_of_a_thing() => Assert.All(PetList.Of(Town(30)), pet => Assert.True(pet.Id < 0));

    [Fact]
    public void A_pet_stays_the_same_after_a_move_a_birth_and_a_death()
    {
        var world = new World(1, []);
        var (mother, father, child) = Family(world, 500);
        var before = PetList.Of(world).Single();
        var baby = Person(world, Sex.Female, 501);
        world.Set(baby, new Family(0, mother.Id, father.Id));
        foreach (var person in (Entity[])[mother, father, child])
        {
            world.Set(person, new Resident(501));
        }
        Same(PetList.Of(world).Single());
        world.Destroy(mother);
        Same(PetList.Of(world).Single());
        world.Destroy(father);
        Same(PetList.Of(world).Single());

        void Same(Pet now) => Assert.Equal((before.Id, before.Kind, before.Name, before.Look, 501), (now.Id, now.Kind, now.Name, now.Look, now.Home));
    }

    [Fact]
    public void A_pet_goes_away_with_its_family()
    {
        var world = new World(1, []);
        var (mother, father, child) = Family(world, 500);
        foreach (var person in (Entity[])[mother, father, child])
        {
            world.Remove<Resident>(person);
            world.Set(person, new Leaving(new(9000, 0), 0));
        }
        var pet = PetList.Of(world).Single();
        Assert.Equal((0, 3), (pet.Home, pet.Owners.Count));
        foreach (var person in (Entity[])[mother, father, child])
        {
            world.Destroy(person);
        }
        Assert.Empty(PetList.Of(world));
    }

    [Fact]
    public void A_traveller_brings_no_pet()
    {
        var world = new World(1, []);
        var person = Person(world, Sex.Male, 1);
        world.Remove<Resident>(person);
        Assert.Empty(PetList.Of(world));
    }

    // The only thing that a new people needs is its row.
    [Fact]
    public void Another_people_gets_other_pets_by_its_data_only()
    {
        var world = Town(200);
        PetBook hunters = new(100, [(PetKind.SlenderDog, 3), (PetKind.HouseDog, 1)]) { Names = new Dictionary<PetKind, IReadOnlyList<string>> { [PetKind.SlenderDog] = ["Bran", "Sceolan"], [PetKind.HouseDog] = ["Aed"] } };
        var pets = PetList.Of(world, _ => hunters);
        Assert.Equal(200, pets.Count);
        Assert.InRange(pets.Count(pet => pet.Kind == PetKind.SlenderDog), 125, 175);
        Assert.All(pets, pet => Assert.Contains(pet.Name, hunters.Names[pet.Kind]));
        Assert.Empty(PetList.Of(world, _ => PetBook.None));
    }

    [Fact]
    public void Each_people_has_pets_and_a_name_for_each_kind()
    {
        foreach (var people in Enum.GetValues<Civilization>())
        {
            var book = CivilizationKinds.Of(people).Pets;
            Assert.InRange(book.InHundred, 1, 100);
            Assert.All(book.Kinds, item => Assert.NotEmpty(book.Names[item.Kind]));
        }
    }
}
