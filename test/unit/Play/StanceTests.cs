using System.Numerics;
using Terra.Play.Work;
using Xunit;

namespace Terra.Play.Tests;

public sealed class StanceTests
{
    // An axe that comes from the right, as in the animation of the people.
    private static readonly Vector2 Edge = new(0.12f, 0.78f);
    private static readonly Vector2 Cut = new(0.8f, 0);

    [Theory]
    [InlineData(0, 5, 0.42f)]
    [InlineData(-3, 0.2f, 0.42f)]
    [InlineData(0.3f, -0.4f, 0.32f)]
    [InlineData(2, 2, 0.2f)]
    [InlineData(0, 0, 0.5f)]
    public void The_edge_of_the_tool_ends_in_the_bark_from_each_side(float east, float south, float radius)
    {
        var trunk = new Vector2(40, 70);
        var from = trunk + new Vector2(east, south);
        var stance = Stance.At(from, trunk, radius, Edge, Cut);
        Assert.Equal(radius - Stance.Bite, Vector2.Distance(trunk, stance.ToGround(Edge)), 3);

        // The body never stands in the trunk, and it looks at it.
        Assert.True(Vector2.Distance(trunk, stance.Place) > radius + 0.3f);
        Assert.True(Vector2.Dot(Vector2.Normalize(stance.ToGround(Vector2.UnitY) - stance.Place), Vector2.Normalize(trunk - stance.Place)) > 0.85f);
    }

    [Fact]
    public void The_body_stays_on_its_side_of_the_trunk()
    {
        var stance = Stance.At(new(-2, 0), Vector2.Zero, 0.4f, Edge, Cut);
        Assert.True(stance.Place.X < 0);
        Assert.Equal(0, stance.Place.Y, 3);
    }
}
