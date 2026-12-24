using Godot;
using Terra.Game.Goods;
using Terra.Game.Transport;
using Terra.Sim.Civilizations;
using Terra.Sim.Goods;
using Terra.Sim.Transport;
using Xunit;

namespace Terra.Game.Tests;

/// <summary>A cart looks real: its wheels touch the ground, they roll and do not slide, and its goods lie on its bed.</summary>
public sealed class CartTests
{
    private static float Hill(float x, float z) => 5 + (0.25f * x) - (0.18f * z) + (0.01f * x * z);

    [Theory]
    [InlineData(1.4f, 0)]
    [InlineData(-1, -1)]
    [InlineData(0.3f, 1.37f)]
    public void Both_wheels_touch_a_slope_and_the_poles_stay_in_the_hands(float east, float south)
    {
        var (wheels, poles) = (new Vector2(12, 7), new Vector2(12 + east, 7 + south));
        var place = CartPose.On(wheels, poles, Hill);
        foreach (var side in (float[])[-1, 1])
        {
            var foot = place * new Vector3(side * CartPose.Track, 0, 0);
            Assert.Equal(Hill(foot.X, foot.Z), foot.Y, 0.03f);
        }
        var hand = place * CartMesh.Hand;
        Assert.InRange(hand.Y - Hill(poles.X, poles.Y), CartMesh.Hand.Y - 0.12f, CartMesh.Hand.Y + 0.12f);
        Assert.Equal(1, place.Basis.Determinant(), 0.001f);
        Assert.True(place.Basis.Z.Dot(new(east, 0, south)) > 0);
    }

    [Fact]
    public void The_wheels_turn_as_far_as_the_cart_rolls()
    {
        static Transform3D At(float x, float turn) =>
            CartPose.On(new(x, 0), new Vector2(x, 0) + new Vector2(1.4f, 0).Rotated(turn), (_, _) => 0);
        Assert.Equal(0.5f, CartPose.Rolled(At(0, 0), At(0.5f, 0), 1), 0.001f);
        Assert.Equal(-0.5f, CartPose.Rolled(At(0.5f, 0), At(0, 0), -1), 0.001f);

        // On the spot, one wheel goes to the front and the other one to the back.
        var (left, right) = (CartPose.Rolled(At(0, 0), At(0, 0.1f), 1), CartPose.Rolled(At(0, 0), At(0, 0.1f), -1));
        Assert.Equal(CartPose.Track * 0.1f, Mathf.Abs(left), 0.002f);
        Assert.Equal(-left, right, 0.002f);
    }

    [Fact]
    public void A_full_load_of_each_good_lies_on_the_bed()
    {
        foreach (var (good, people) in GoodKinds.All.SelectMany(good => Enum.GetValues<Civilization>().Select(people => (good, people))))
        {
            var look = GoodLooks.Of(good, people);
            var most = CarrierKinds.Of(CarrierType.HandCart).Capacity(good);
            var form = CartLoad.FormOf(look, most);
            Assert.True(Stacks.Most(look, form) >= most, $"{good} does not fit.");
            var half = look.Size / 2;
            foreach (var place in CartLoad.Places(look, most, 3, most))
            {
                Assert.True(place.Origin.Y >= CartLoad.Floor - 0.001f, $"{good} is in the floor.");
                Assert.True(place.Origin.Y < CartLoad.Floor + 0.75f, $"{good} is too high.");
                Assert.True(Mathf.Abs(place.Origin.X) + (half.Z * 0.8f) < (CartLoad.Wide / 2) + 0.05f, $"{good} hangs over the side.");
            }
        }
    }
}
