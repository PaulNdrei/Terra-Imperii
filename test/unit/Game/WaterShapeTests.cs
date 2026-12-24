using Godot;
using Terra.Game.Land;
using Xunit;

namespace Terra.Game.Tests;

/// <summary>What the shaders read about the water. A picture has one value for each corner.</summary>
public sealed class WaterShapeTests
{
    private const int Side = 40;

    private static int At(int column, int row) => (row * Side) + column;

    private static float[] Each(Func<int, int, float> value) => [.. Enumerable.Range(0, Side * Side).Select(i => value(i % Side, i / Side))];

    // Snow and grass fade between these depths. A step there shows as a straight line on the ground.
    [Theory]
    [InlineData(0.3f, 0)]
    [InlineData(0.42f, 0)]
    [InlineData(0.6f, 0)]
    [InlineData(0.2f, 0.05f)]
    public void The_ground_beside_the_water_becomes_dry_with_no_step(float bank, float rise)
    {
        // Water in the first five columns, then one corner that the rules know, then ground that is almost flat.
        var height = Each((column, _) => column < 5 ? -1 : bank + ((column - 5) * rise));
        var depth = Each((column, _) => column < 5 ? 1 : column == 5 ? -bank : Relief.Dry);
        WaterShapes.ContinueShore(depth, height, Side);
        Assert.Equal(1, depth[At(4, 20)]);
        Assert.Equal(-bank, depth[At(5, 20)], 0.001f);
        Assert.Equal(Relief.Dry, depth[At(24, 20)]);
        for (var column = 6; column < 24; column++)
        {
            var (before, now) = (depth[At(column - 1, 20)], depth[At(column, 20)]);
            Assert.True(now <= before + 0.001f, $"It rises at {column}.");
            Assert.True(before < -0.75f || before - now < 0.25f, $"A step from {before} to {now} at {column}.");
        }
    }

    [Fact]
    public void Ground_high_over_the_water_stays_dry()
    {
        var depth = Each((column, _) => column < 5 ? 1 : Relief.Dry);
        WaterShapes.ContinueShore(depth, Each((column, _) => column < 5 ? -1 : 9), Side);
        Assert.Equal(Relief.Dry, depth[At(6, 20)]);
    }

    [Fact]
    public void A_ford_looks_as_wide_as_people_can_walk_and_its_end_is_soft()
    {
        // The river goes from west to east, and the ford is from column 17 to 22.
        var depth = Each((column, row) => row is < 10 or > 30 ? Relief.Dry : column is >= 17 and <= 22 ? 0.3f : 1.5f);
        var seen = WaterShapes.SeenBed(depth, Each((_, _) => 1), Side);
        Assert.All(Enumerable.Range(17, 6), column => Assert.Equal(0.3f, seen[At(column, 20)]));
        Assert.InRange(seen[At(23, 20)], 0.5f, 1.2f);
        Assert.True(seen[At(23, 20)] < seen[At(24, 20)] && seen[At(24, 20)] < seen[At(25, 20)]);
        Assert.Equal(1.5f, seen[At(32, 20)], 0.001f);
        Assert.Equal(1.5f, depth[At(23, 20)]);
    }

    [Fact]
    public void Where_nothing_is_a_river_the_bed_looks_as_it_is()
    {
        var depth = Each((column, _) => column * 0.1f);
        Assert.Equal(depth, WaterShapes.SeenBed(depth, new float[depth.Length], Side));
    }

    [Fact]
    public void Foam_is_strong_at_a_stone_and_goes_away_with_the_river()
    {
        var foam = new float[Side * Side];
        WaterShapes.Stir(foam, Side, new(20, 20), 1, Vector2.Right);
        Assert.Equal(1, foam[At(20, 20)], 0.001f);
        Assert.True(foam[At(22, 20)] > foam[At(18, 20)] * 1.5f, "Behind the stone there is more foam than before it.");
        Assert.Equal(foam[At(20, 18)], foam[At(20, 22)], 0.001f);
        Assert.Equal(0, foam[At(30, 20)]);
        WaterShapes.Stir(foam, Side, new(0, 39), 1, Vector2.Zero);
        Assert.Equal(1, foam[At(0, 39)], 0.001f);
    }
}
