using Godot;
using Terra.Game.Land;
using Terra.Game.Water;
using Terra.Play.Maps;
using Terra.Sim.Terrain;
using Xunit;
using SimLand = Terra.Sim.Terrain.Land;

namespace Terra.Game.Tests;

/// <summary>The eye must not see where the map ends.</summary>
public sealed class GroundEdgeTests
{
    // The relief outside the map repeats the heights of the edge, so a small bump becomes a long ridge. A stripe changes
    // little on the way out and much across it. A natural ground changes the same in both ways.
    [Theory]
    [InlineData("naples")]
    [InlineData("latium")]
    public void The_ground_outside_the_map_has_no_long_stripes(string name)
    {
        var land = NewGame.Create(GameChoices.At(name), []).All<SimLand>()[0].Component;
        var relief = new Relief(land);
        var kinds = new GroundKinds(relief, LandCharacter.Of(land));
        const int step = 10;
        foreach (var (kind, values) in (ReadOnlySpan<(string, byte[])>)[("green", kinds.Green), ("light", kinds.Light), ("bare", kinds.Bare), ("gravel", kinds.Gravel)])
        {
            var (outwards, across) = (0f, 0f);
            for (var row = Relief.Border; row < Relief.Border + land.Rows; row += 3)
            {
                for (var column = Relief.Border + land.Columns + 80; column < relief.Size - 40; column += 7)
                {
                    var i = (row * relief.Size) + column;
                    outwards += Mathf.Abs(values[i + step] - values[i]);
                    across += Mathf.Abs(values[i + (step * relief.Size)] - values[i]);
                }
            }
            Assert.True(across <= outwards * 1.6f, $"{kind}: {outwards} outwards and {across} across");
        }
    }

    // The help for a field colors the ground where grain can grow. A dry map has pale grass on good soil.
    [Fact]
    public void The_help_for_a_field_follows_the_soil_and_not_the_color_of_the_grass()
    {
        var land = NewGame.Create(GameChoices.At("alexandria"), []).All<SimLand>()[0].Component;
        var relief = new Relief(land);
        var fertile = WetGround.Fertile(relief);
        for (var i = 0; i < 400; i++)
        {
            var (column, row) = (20 + (i % 20 * 35), 20 + (i / 20 * 35));
            var around = Enumerable.Range(0, 169).Select(n => land.FertilityAt((column + (n % 13) - 6) * SimLand.CellSize, (row + (n / 13) - 6) * SimLand.CellSize) / 100f).ToList();
            Assert.InRange(relief.Sample(fertile, column * Relief.Cell, row * Relief.Cell), around.Min() - 0.01f, around.Max() + 0.01f);
        }
        Assert.Contains(fertile, value => value > 128);
    }
}
