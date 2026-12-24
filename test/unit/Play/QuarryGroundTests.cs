using Terra.Play.Build;
using Terra.Sim;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Terrain;
using Terra.Sim.Tests;
using Xunit;

namespace Terra.Play.Tests;

public sealed class QuarryGroundTests
{
    [Fact]
    public async Task The_nearest_quarry_place_is_free_and_near_the_city()
    {
        var town = new SmallTown(ground: (c, r) => (c > 40 && r > 40) || (c < 12 && r < 12) ? Ground.Stone : Ground.Grass);
        var near = (await Nearest(town.World, SmallTown.At(20, 20)))!;
        Assert.True(near.Column < 12, near.ToString());
        town.Building(BuildingType.Quarry, 2, 2);
        town.Building(BuildingType.Quarry, 6, 7);
        town.Building(BuildingType.Quarry, 0, 7);
        var next = (await Nearest(town.World, SmallTown.At(20, 20)))!;
        Assert.True(next.Column >= 40, next.ToString());
    }

    [Fact]
    public void The_pointer_finds_the_stone_beside_it()
    {
        var town = new SmallTown(ground: (c, r) => c >= 40 && r >= 40 ? Ground.Stone : Ground.Grass);
        var ground = new QuarryGround(town.World);
        Assert.True(ground.Snap(SmallTown.At(41, 41), 0).Fits);
        Assert.Equal(Refusal.NeedsStone, ground.Snap(SmallTown.At(20, 20), 0).Reason);
    }

    [Fact]
    public async Task A_land_with_no_stone_has_no_place() =>
        Assert.Null(await Nearest(new SmallTown().World, SmallTown.At(20, 20)));

    [Theory]
    [InlineData(12UL)]
    [InlineData(2UL)]
    public async Task A_new_game_has_a_place_for_a_quarry(ulong seed)
    {
        var world = NewGame.Create(GameChoices.Land(seed), []);
        var place = await Nearest(world, world.All<Land>()[0].Component.Start);
        Assert.NotNull(place);
        Assert.Equal(Refusal.None, Placement.Check(world, place, Ownership.FirstCity));
    }

    private static async Task<Building?> Nearest(World world, Position from)
    {
        var ground = new QuarryGround(world);
        await ground.Look(from);
        Assert.False(ground.IsLooking);
        return ground.Nearest;
    }
}
