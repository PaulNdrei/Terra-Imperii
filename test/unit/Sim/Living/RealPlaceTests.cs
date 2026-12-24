using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Farming;
using Terra.Sim.Goods;
using Terra.Sim.Living;
using Terra.Sim.Terrain;
using Xunit;

namespace Terra.Sim.Tests.Living;

// The first village of a real place, with what a good player builds in the first days. Then nobody helps it.
public sealed class RealPlaceTests
{
    // Rome in each place, and each other people at home and in a strange land.
    public static TheoryData<string, Civilization> Cities =>
    [
        .. NewGame.Maps.Select(name => (name, Civilization.Rome)),
        ("alexandria", Civilization.Egypt),
        ("latium", Civilization.Egypt),
    ];

    [Theory]
    [MemberData(nameof(Cities))]
    public void A_village_of_a_real_place_lives_for_two_years(string name, Civilization civilization)
    {
        var world = NewGame.Create(GameChoices.At(name) with { People = civilization }, GameRules.Systems());
        var start = Cell.Of(Placement.TheLand(world).Start);
        Entity Put(BuildingType type, int east, int south) => Village.Put(world, type, new(start.C + east, start.R + south), 0);
        Put(BuildingType.Well, 4, 2);
        Put(BuildingType.Mill, 12, -14);
        Put(BuildingType.Bakery, 3, -18);
        Put(BuildingType.WoodCamp, -20, 14);
        Put(BuildingType.Hut, -14, 6);
        Put(BuildingType.Hut, 9, 9);
        var farm = Put(BuildingType.Farm, -4, 20);
        Farms.AddField(world, farm, Farms.Suggest(world, world.Get<Building>(farm), 60));
        for (var i = 0; i < 8 * Calendar.TicksPerDay; i++)
        {
            world.Tick();
        }
        var log = CityLog.Of(world);
        Assert.True(world.All<Needs>().Count >= 14, $"{world.All<Needs>().Count} people, {log}");
        Assert.Equal((0, 0, 0), (log.DiedOfHunger, log.DiedOfThirst, log.Left));

        // Around Athens there is little wood, and nobody plays here. So in one of six games somebody freezes.
        Assert.InRange(log.DiedOfCold, 0, 1);
        Assert.True(SmallTown.TotalOf(world, Good.Bread) > 0);
    }
}
