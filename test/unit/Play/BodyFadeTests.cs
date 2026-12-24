using System.Numerics;
using Terra.Play.Direct;
using Xunit;

namespace Terra.Play.Tests;

// The player changes between the view from behind and the view from the eyes, on open ground.
public sealed class BodyFadeTests
{
    private readonly CameraArm _arm = new();
    private readonly BodyFade _fade = new();

    private bool IsAtEyes(bool isFirstPerson) => isFirstPerson && _arm.Distance < 0.5f;

    private void Look(bool isFirstPerson, float seconds)
    {
        _arm.Follow(Vector3.UnitX, Vector3.UnitZ, 0.6f, isFirstPerson ? 0 : 3.1f, (_, most) => most, seconds);
        _fade.Follow(IsAtEyes(isFirstPerson), CameraArm.Shown(_arm.Distance), seconds);
    }

    [Theory]
    [InlineData(30)]
    [InlineData(60)]
    [InlineData(144)]
    public void The_body_comes_back_only_when_the_camera_is_out_of_the_head(int pictures)
    {
        Look(true, 1f / pictures);
        for (var i = 0; i < pictures; i++)
        {
            Look(false, 1f / pictures);
            Assert.True(_arm.Distance > 0.6f || _fade.Shown == 0, $"{_fade.Shown} of the body shows at {_arm.Distance} m.");
        }
        Assert.Equal(1, _fade.Shown);
    }

    [Theory]
    [InlineData(30)]
    [InlineData(60)]
    [InlineData(144)]
    public void The_body_is_gone_before_the_camera_is_at_the_eyes(int pictures)
    {
        Look(false, 1f / pictures);
        while (!IsAtEyes(true))
        {
            var before = _fade.Shown;
            Look(true, 1f / pictures);
            if (IsAtEyes(true))
            {
                Assert.InRange(before, 0, 0.1f);
            }
        }
    }

    [Fact]
    public void The_things_in_the_hands_show_at_the_eyes()
    {
        Look(false, 0.1f);
        for (var i = 0; i < 20; i++)
        {
            Look(true, 0.1f);
        }
        Assert.Equal(1, _fade.Shown);
    }

    [Fact]
    public void A_body_that_comes_near_fades_in_more_than_one_picture()
    {
        _fade.Follow(false, 0, 1 / 60f);
        Assert.InRange(_fade.Shown, 0.5f, 0.9f);
    }
}
