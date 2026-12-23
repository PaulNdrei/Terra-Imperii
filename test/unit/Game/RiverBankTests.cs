using Godot;
using Terra.Game.Land;
using Terra.Sim.Terrain;
using Xunit;
using SimLand = Terra.Sim.Terrain.Land;

namespace Terra.Game.Tests;

/// <summary>What stands in the water and beside it.</summary>
public sealed class RiverBankTests
{
    private static readonly Relief Land = new(NewGame.Create(12, []).All<SimLand>()[0].Component);

    [Fact]
    public void Each_stone_in_the_river_rests_on_the_bed_and_comes_out_of_the_water()
    {
        Assert.InRange(Land.Stones.Count, 20, 2000);
        Assert.All(Land.Stones, stone =>
        {
            Assert.InRange(Land.DepthAt(stone.Place.X, stone.Place.Z), 0.05f, 0.5f);
            Assert.Equal(Land.HeightAt(stone.Place.X, stone.Place.Z), stone.Place.Y);
            Assert.True(stone.Size * RiverStones.Top > Land.DepthAt(stone.Place.X, stone.Place.Z));
        });
    }

    // People walk through a ford, and the rules know nothing of these stones.
    [Fact]
    public void No_stone_stands_in_a_ford() => Assert.All(Land.Stones, stone =>
        Assert.Contains(Enumerable.Range(0, 16), i =>
        {
            var way = Vector2.Right.Rotated(i * Mathf.Tau / 16) * 6;
            return Land.DepthAt(stone.Place.X + way.X, stone.Place.Z + way.Y) > 1;
        }));

    [Fact]
    public void Reeds_stand_in_groups_with_empty_bank_between_them()
    {
        var none = new float[Land.Size * Land.Size];
        var side = Undergrowth.Tiles(Land);
        var reeds = Enumerable.Range(0, side * side)
            .SelectMany(tile => Undergrowth.Find(Land, none, none, tile % side, tile / side))
            .Where(item => item.Kind == PlantKind.Reeds)
            .Select(item => new Vector2(item.Copy.Place.X, item.Copy.Place.Z))
            .ToList();
        var alone = reeds.Count(reed => !reeds.Any(other => other != reed && other.DistanceTo(reed) < 4));
        Assert.True(reeds.Count > 200, $"{reeds.Count} reeds");
        Assert.True(alone * 10 < reeds.Count, $"{alone} of {reeds.Count} reeds are alone.");
    }
}
