using Terra.Sim.Borders;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.Living;
using Terra.Sim.Orders;
using Terra.Sim.Paths;
using Terra.Sim.Sight;
using Terra.Sim.Terrain;
using Terra.Sim.Tests.Living;
using Terra.Sim.Water;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests.Cities;

public sealed class NeighborTests
{
    [Fact]
    public void A_neighbor_starts_far_away_with_the_same_village_and_a_way_between()
    {
        for (ulong seed = 1; seed <= 6; seed++)
        {
            HasAFairNeighbor(NewGame.Create(GameChoices.Land(seed) with { Neighbors = [Civilization.Rome] }, []));
        }
    }

    [Fact]
    public void A_map_of_a_real_place_has_a_neighbor_too() =>
        Assert.All(NewGame.Maps, name => HasAFairNeighbor(NewGame.Create(GameChoices.At(name) with { Neighbors = [Civilization.Rome] }, [])));

    // On each of these lands, all six cities lived for three years: see the pull request of #167.
    [Fact]
    public void Five_neighbors_have_a_good_place_each_and_no_two_share_one()
    {
        for (ulong seed = 1; seed <= 4; seed++)
        {
            var world = Create(GameChoices.Land(seed), 5);
            Assert.Equal(5, world.All<City>().Count);
            var territory = new Territory();
            var land = world.All<Land>()[0].Component;
            var cities = Ownership.Cities(world);
            Assert.Equal(cities.Count, cities.Select(city => world.TryGet<City>(new(city), out var known) ? known.Name : "").Distinct().Count());
            foreach (var city in cities.Skip(1))
            {
                Assert.All(Ownership.All<Building>(world, city), item => Assert.Equal(city, territory.At(world, Cell.Of(item.Component.Middle))));
                Assert.True(new Ways().CanReach(world, Door(world, Ownership.FirstCity), Door(world, city)));
                var middle = Cell.Of(Ownership.Middle(world, city));
                Assert.All(cities.Where(other => other != city), other => Assert.True(Apart(middle, Cell.Of(Ownership.Middle(world, other))) >= 56));
                Assert.InRange(land.FreshWaterDistance(middle.Center.X, middle.Center.Z), 0, 220_000);
            }
            Assert.True(world.All<City>().Select(item => Character.Of(world, item.Entity.Id)).Distinct().Count() == 5);
        }
    }

    // So the flags on the page of a new game stay where they are when the player adds one more city.
    [Fact]
    public void One_more_neighbor_never_moves_the_others()
    {
        Position[] Places(int count) => [.. Create(GameChoices.Land(5), count).All<City>().Select(item => item.Component.Middle)];
        var all = Places(5);
        Assert.Equal(all[..1], Places(1));
        Assert.Equal(all[..3], Places(3));
        Assert.Empty(Places(0));
    }

    [Fact]
    public void A_small_map_has_as_many_neighbors_as_it_has_room_for() =>
        Assert.Equal(2, Create(GameChoices.At("naples"), 5).All<City>().Count);

    private static World Create(GameChoices choices, int neighbors) =>
        NewGame.Create(choices with { Neighbors = [.. Enumerable.Repeat(Civilization.Rome, neighbors)] }, []);

    private static int Apart(Cell a, Cell b) => Math.Max(Math.Abs(a.C - b.C), Math.Abs(a.R - b.R));

    private static void HasAFairNeighbor(World world)
    {
        var (city, _) = Assert.Single(world.All<City>());
        Assert.Equal(Kinds(world, Ownership.FirstCity), Kinds(world, city.Id));
        Assert.Equal(Ownership.All<Citizen>(world, Ownership.FirstCity).Count, Ownership.All<Citizen>(world, city.Id).Count);
        var (ours, theirs) = (Door(world, Ownership.FirstCity), Door(world, city.Id));
        Assert.True(Math.Max(Math.Abs(ours.C - theirs.C), Math.Abs(ours.R - theirs.R)) > 50);
        Assert.True(new Ways().CanReach(world, ours, theirs));
        var buildings = Ownership.All<Building>(world, city.Id).Select(item => item.Component).ToArray();
        Assert.DoesNotContain(world.All<Tree>(), tree => buildings.Any(building => building.Covers(Cell.Of(world.Get<Position>(tree.Entity)))));
    }

    // The village itself fits on the small meadow, but the sand around it feeds nobody.
    [Theory]
    [InlineData(12, false)]
    [InlineData(40, true)]
    public void A_neighbor_never_starts_where_the_soil_cannot_feed_a_town(int meadow, bool starts)
    {
        var town = new SmallTown(200, (c, r) => c < 4 ? Ground.River : Math.Max(Math.Abs(c - 32), Math.Abs(r - 32)) <= meadow ? Ground.Grass : Ground.Sand,
            climate: Climate.Wet);
        Assert.Equal(starts, NeighborSite.Find(town.World, GameChoices.MostNeighbors).Count > 0);
    }

    // The save is from the moment when the first messenger is on the way.
    [Fact]
    public void A_loaded_game_with_a_neighbor_goes_on_in_the_same_way()
    {
        var world = NewGame.Create(GameChoices.Land(1) with { Neighbors = [Civilization.Rome] }, GameRules.Systems());
        while (world.All<Journey>().Count == 0)
        {
            world.Tick();
        }
        var loaded = world.Copy(GameRules.Systems());
        for (var i = 0; i < 2_500; i++)
        {
            world.Tick();
            loaded.Tick();
        }
        Assert.Equal(world.StateHash(), loaded.StateHash());
    }

    [Fact]
    public void The_mayor_builds_what_the_city_lacks_and_pays_with_its_own_goods()
    {
        var (town, city, ours, _) = Neighbors.Two([(Good.Wood, 40), (Good.Stone, 40)], [(Good.Wood, 60), (Good.Stone, 40), (Good.Tool, 9), (Good.Bread, 60)]);
        town.Tree(70, 80);
        town.Until(() => Has(town, city, BuildingType.WoodCamp), 500);
        var most = 0;
        town.Until(() =>
        {
            most = Math.Max(most, Ownership.All<Site>(town.World, city).Count);
            return Has(town, city, BuildingType.Farm);
        }, 6_000);
        Assert.Equal(1, most);
        Assert.Equal(3, Ownership.All<Building>(town.World, Ownership.FirstCity).Count + 1);
        Assert.Equal((40, 40), (town.Stored(ours, Good.Wood), town.Stored(ours, Good.Stone)));
    }

    // A temple that waits for stone stopped all other work once, and the city froze.
    [Fact]
    public void The_mayor_starts_nothing_that_the_city_cannot_pay_but_always_a_wood_camp()
    {
        var (town, city, _, _) = Neighbors.Two([], [(Good.Wood, 60), (Good.Tool, 9), (Good.Bread, 60)]);
        town.Tree(70, 80);
        var blocked = town.Site(BuildingType.Temple, 80, 66).For(town, city);
        town.Until(() => Has(town, city, BuildingType.WoodCamp), 500);
        town.World.Destroy(blocked);
        town.Run(5_000);
        Assert.All(Ownership.All<Building>(town.World, city), item => Assert.NotEqual(BuildingType.Mill, item.Component.Type));
    }

    // With the fog, the neighbor must first find us. In land 8 that takes longer than in most lands. The year stays as calm
    // and as clear as without the fog. One land is enough here, because a year of a whole city is slow.
    [Fact]
    public void A_year_with_a_neighbor_in_the_fog_brings_two_or_three_messengers_and_no_closed_doors()
    {
        var world = NewGame.Create(GameChoices.Land(8) with { Neighbors = [Civilization.Rome], Vision = new(IsMapKnown: true, HasFog: true) }, GameRules.Systems());
        var city = world.All<City>().Single().Entity.Id;
        var people = Ownership.All<Citizen>(world, city).Count;
        List<int> messengers = [];
        for (var i = 0; i < Calendar.TicksPerYear; i++)
        {
            world.Tick();
            foreach (var (person, journey) in world.All<Journey>())
            {
                if (journey is { Host: Ownership.FirstCity, Stage: Stage.Wait, Answer: Choice.None } && i % 50 == 0)
                {
                    messengers.Add(i);
                    OrderSystem.Give(world, new AnswerMessenger(person.Id, journey.Choices[0]));
                }
            }
        }
        Assert.InRange(messengers.Count, 2, 3);
        Assert.InRange(messengers[0], 3_000, 9_000);
        Assert.Equal(Stance.Open, Relations.Of(world, city, Ownership.FirstCity).Stance);
        Assert.True(Ownership.All<Citizen>(world, city).Count >= people);
    }

    private static bool Has(SmallTown town, int city, BuildingType type) =>
        Ownership.All<Building>(town.World, city).Any(item => item.Component.Type == type);

    // Only a village far from the river of a dry land needs a canal.
    private static IEnumerable<BuildingType> Kinds(World world, int city) =>
        Ownership.All<Building>(world, city).Select(item => item.Component.Type).Where(type => type != BuildingType.Canal);

    private static Cell Door(World world, int city) => Ownership.All<Building>(world, city)[0].Component.Entrance;

    [Fact]
    public void The_neighbor_lives_on_open_ground_where_the_player_can_see_it()
    {
        foreach (var seed in (ulong[])[2, 7, 12])
        {
            var world = NewGame.Create(GameChoices.Land(seed) with { Neighbors = [Civilization.Rome] }, []);
            var middle = Ownership.Middle(world, world.All<City>().Single().Entity.Id);
            var near = world.All<Terra.Sim.Terrain.Tree>().Select(item => world.Get<Position>(item.Entity))
                .Count(at => Math.Abs(at.X - middle.X) < 36_000 && Math.Abs(at.Z - middle.Z) < 36_000);
            Assert.InRange(near, 0, 30);
        }
    }
}
