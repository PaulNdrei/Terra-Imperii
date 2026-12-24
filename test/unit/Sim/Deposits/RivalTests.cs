using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Deposits;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using Terra.Sim.Tests.Cities;
using Terra.Sim.Tests.Living;
using Xunit;

namespace Terra.Sim.Tests.Deposits;

// Two cities that want the stone of the same place.
public sealed class RivalTests
{
    private const int Day = Calendar.TicksPerDay;

    // Ours is in the west and theirs in the east. Zone 1 is in the middle, and zone 2 lies behind their city.
    private static (SmallTown Town, int City) Two(int middle, int behind)
    {
        (int Zone, int Rich) Zone(int c, int r) => r is < 20 or > 40 ? (0, 0) : c is >= 45 and < 60 ? (1, 60) : c >= 104 ? (2, 90) : (0, 0);
        var town = new SmallTown(130, (c, r) => Zone(c, r).Zone > 0 ? Ground.Stone : Ground.Grass, zones: Zone);
        var city = town.City(90, 55);
        town.Deposit(1, middle, heart: SmallTown.At(52, 30));
        if (behind > 0)
        {
            town.Deposit(2, behind, heart: SmallTown.At(116, 30));
        }
        town.Building(BuildingType.Store, 14, 50, 0, (Good.Stone, 60), (Good.Bread, 60), (Good.Wood, 60));
        town.Building(BuildingType.Store, 88, 50, 0, (Good.Wood, 40), (Good.Tool, 9), (Good.Bread, 70)).For(town, city);
        town.Building(BuildingType.Well, 20, 50);
        town.Building(BuildingType.Well, 94, 50).For(town, city);
        for (var i = 0; i < 4; i++)
        {
            town.Settler(14 + i, 58);
            town.Settler(88 + i, 58).For(town, city);
        }
        for (var i = 0; i < 30; i++)
        {
            town.Tree(80 + (i % 6 * 2), 70 + (i / 6 * 2));
        }
        town.Meet(city);
        return (town, city);
    }

    private static Building? Theirs(SmallTown town, int city) =>
        Ownership.All<Building>(town.World, city).Where(item => item.Component.Type == BuildingType.Quarry).Select(item => item.Component).LastOrDefault();

    private static int ZoneOf(SmallTown town, Building building) => Digging.Under(town.World, building)!.Value.Deposit.Zone;

    [Fact]
    public void The_mayor_takes_the_rich_zone_and_not_the_one_where_we_dig()
    {
        var (town, city) = Two(1_000, 1_000);
        town.Building(BuildingType.Quarry, 48, 28);
        town.Until(() => Theirs(town, city) != null, 2 * Day);
        Assert.Equal(2, ZoneOf(town, Theirs(town, city)!));
    }

    [Fact]
    public void The_mayor_sees_the_end_of_its_stone_and_opens_the_next_place_before_it()
    {
        var (town, city) = Two(1_000, 1_000);
        var old = town.Building(BuildingType.Quarry, 108, 24).For(town, city);
        var (entity, zone) = town.World.All<Deposit>().Single(item => item.Component.Zone == 2);
        town.World.Set(entity, zone with { Left = 150 });
        town.Until(() => ZoneOf(town, Theirs(town, city)!) == 1, 2 * Day);
        Assert.True(town.World.Get<Deposit>(entity).Left > 0);

        // Nothing is left there, so the old quarry makes room.
        town.World.Set(entity, zone with { Left = 0 });
        town.Until(() => !town.World.Has<Building>(old), 3 * Day);
    }

    [Theory]
    [InlineData(Choice.Accept)]
    [InlineData(Choice.Refuse)]
    public void A_neighbor_with_no_stone_asks_before_it_digs_where_we_dig(Choice answer)
    {
        var (town, city) = Two(1_000, 0);
        town.Building(BuildingType.Quarry, 48, 28);
        town.Until(() => town.Messenger(Purpose.AskToDig) != 0, 3 * Day);
        Assert.Null(Theirs(town, city));
        Assert.Empty(town.World.All<Grievance>());
        town.Answer(Purpose.AskToDig, answer);
        if (answer == Choice.Accept)
        {
            Assert.True(town.Feels(city).Trust > 0);
            town.Until(() => Theirs(town, city) != null, 2 * Day);
            Assert.Equal(1, ZoneOf(town, Theirs(town, city)!));
        }
        else
        {
            Assert.True(town.Feels(city).Points(RelationCause.RefusedHelp) < 0);
            town.Run(2 * Day);
            Assert.Null(Theirs(town, city));
        }
    }

    [Theory]
    [InlineData(Choice.TakeAway)]
    [InlineData(Choice.GiveGift)]
    public void A_neighbor_speaks_when_we_dig_later_in_its_zone_and_little_is_left(Choice answer)
    {
        var (town, city) = Two(1_000, 0);
        // So far from their quarry, ours does not stand on their land. Else they would complain about the land.
        town.Building(BuildingType.Quarry, 53, 21).For(town, city);
        var ours = town.Building(BuildingType.Quarry, 45, 35);
        var (entity, zone) = town.World.All<Deposit>().Single();

        // With much stone in the ground, there is enough for both.
        town.Run(Day);
        Assert.DoesNotContain(town.World.All<Journey>(), item => item.Component.Purpose == Purpose.AskToShare);
        town.World.Set(entity, zone with { Left = 400 });
        town.Answer(Purpose.AskToShare, answer);
        Assert.True(town.Feels(city).Trust > 0);
        Assert.Equal(answer == Choice.TakeAway, !town.World.Has<Building>(ours) || town.World.Has<Demolition>(ours));
    }
}
