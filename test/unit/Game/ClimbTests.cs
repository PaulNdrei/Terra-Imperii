using System.Numerics;
using Terra.Play.Pets;
using Xunit;

namespace Terra.Game.Tests;

/// <summary>The walls and roofs of the real houses that a cat of Egypt reaches.</summary>
public class ClimbTests
{
    [Theory]
    [InlineData("egypt/house")]
    [InlineData("egypt/villa")]
    [InlineData("egypt/bakery")]
    public void A_cat_finds_high_places_on_a_building_of_Egypt(string name)
    {
        var map = Of(name);
        Assert.True(map.Perches.Count(perch => perch.Top.At.Y > 1.8f) >= 2);
        foreach (var perch in map.Perches)
        {
            Assert.Equal(0, perch.Start.At.Y);
            Assert.Equal(map.TopAt(perch.Top.Flat), perch.Top.At.Y, 2);
            var at = perch.Start;
            foreach (var spot in perch.Up)
            {
                // It walks on the thing below it, and it jumps only on what a cat can reach.
                Assert.InRange(spot.At.Y - at.At.Y, -1.8f, spot.Jump ? 1.75f : 3);
                for (var share = 0f; share < 1 && !spot.Jump; share += 0.1f)
                {
                    var place = Vector3.Lerp(at.At, spot.At, share);
                    Assert.InRange(place.Y - map.TopAt(new(place.X, place.Z)), -0.3f, 0.3f);
                }
                at = spot;
            }
        }
    }

    private static ClimbMap Of(string name)
    {
        var file = new Glb(name);
        return new([.. file.Triangles("Body").SelectMany(t => t).Select(Plain)], [.. file.Triangles("Roof").SelectMany(t => t).Select(Plain)]);
    }

    private static Vector3 Plain(Godot.Vector3 v) => new(v.X, v.Y, v.Z);
}
