using Terra.Game.People;
using Terra.Game.Play;
using Terra.Play.Fights;
using Xunit;
using Spin = System.Numerics.Quaternion;
using Vector3 = System.Numerics.Vector3;

namespace Terra.Game.Tests;

public sealed class HeldTests
{
    [Fact]
    public void Each_movement_of_a_fight_has_the_animation_of_the_same_name() =>
        Assert.All(Enum.GetValues<FightMove>(), move => Assert.Equal($"{move}", $"{Held.MotionOf(move)}"));

    // The shield is 52 cm high over the hand and under it, and 33.5 cm wide to each side.
    [Theory]
    [InlineData(1.0f, 0.3f)]
    [InlineData(0.4f, 0.3f)]
    [InlineData(0.4f, -0.3f)]
    [InlineData(0.4f, 2.0f)]
    [InlineData(0.4f, -2.0f)]
    public void A_shield_rolls_in_the_hand_and_not_into_the_ground(float high, float roll)
    {
        // The model lies on its back. A quarter of a turn makes it stand.
        var way = Spin.CreateFromAxisAngle(Vector3.UnitX, roll - (MathF.PI / 2));
        var held = Gear.OverTheGround(high, way, 1);
        Assert.Equal(high > 0.9f, held == way);
        var lowest = new[] { -0.335f, 0.335f }.SelectMany(_ => new[] { -0.52f, 0.52f }, (x, y) => Vector3.Transform(new Vector3(0, x, y), held).Y).Min();
        Assert.InRange(high + lowest, 0, 1);
    }
}
