using Godot;
using Terra.Game.Land;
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
}
