using Godot;
using Terra.Game.Transport;
using Terra.Game.Water;
using Terra.Play.Water;
using Terra.Sim.Terrain;
using Terra.Sim.Water;
using Xunit;

namespace Terra.Game.Tests;

/// <summary>A bridge is one cell of 2 metres over a ditch, and a cart is nearly as wide.</summary>
public sealed class CanalFloorTests
{
    private const float Ground = 5;

    // A canal along Z in the column 10, and a bridge over it from X = 20 to 22.
    private static readonly CanalFloor Floor = new(
        new ChannelShape(null, Enumerable.Range(0, 20).ToDictionary(row => new Cell(10, row), _ => new Channel(4_600, true))), [new(10, 10)]);

    [Fact]
    public void A_cart_that_turns_beside_or_on_a_bridge_stays_level()
    {
        for (var x = 18.1f; x < 24; x += 0.2f)
        {
            for (var z = 20.1f; z < 22; z += 0.2f)
            {
                for (var turn = 0; turn < 24; turn++)
                {
                    var wheels = new Vector2(x, z);
                    var place = CartPose.On(wheels, wheels + (Vector2.Right * 1.4f).Rotated(turn * Mathf.Tau / 24), Floor.BelowWheels(wheels, (_, _) => Ground));
                    Assert.Equal(1, place.Basis.Y.Y, 0.0001f);
                    Assert.Equal(Ground, place.Origin.Y);
                }
            }
        }
    }

    [Fact]
    public void A_cart_in_a_new_ditch_stands_on_its_bed_and_feet_do_too()
    {
        var wheels = new Vector2(21, 31);
        Assert.InRange(Floor.BelowWheels(wheels, (_, _) => Ground)(21, 31), 4, 4.5f);
        Assert.InRange(Floor.At(21, 31, Ground), 4, 4.5f);
        Assert.Equal(Ground, Floor.At(21, 21, Ground));
    }
}
