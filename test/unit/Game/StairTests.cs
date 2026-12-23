using Godot;
using Terra.Game.Buildings;
using Xunit;

namespace Terra.Game.Tests;

/// <summary>The stair of a stone base goes down to the land, also on a steep hill.</summary>
public sealed class StairTests
{
    [Theory]
    [InlineData(1, 0)]
    [InlineData(3, 0.3f)]
    [InlineData(6, 0)]
    [InlineData(4, 0.55f)]
    [InlineData(6, 0.6f)]
    public void The_last_step_meets_the_land(float drop, float slope)
    {
        var steps = Masonry.Steps(Vector3.Zero, (_, z) => -drop - (slope * z) - 0.35f);
        Assert.NotEmpty(steps);
        Assert.InRange(steps[^1].High - steps[^1].Ground, -0.06f, 0.4f);
    }
}
