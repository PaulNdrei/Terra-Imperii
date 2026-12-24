using System.Numerics;
using Terra.Play.Direct;
using Xunit;

namespace Terra.Play.Tests;

// The body stands or walks between walls that are boxes, as in a quarry. A player turns 2 radians in a second.
public sealed class CameraArmTests
{
    private const float Picture = 1 / 30f;
    private const float Turning = 2 * Picture;
    private const float Aside = 0.6f;
    private const float Behind = 3.1f;
    private const float Room = 0.2f; // between the camera and a wall

    // A wall can pull the camera by 9 m in a second. Without the look to the sides it is 90.
    private const float LargestStep = 0.3f;

    private static readonly (Vector3 Low, Vector3 High)[] Pit =
    [
        (new(-9, 0, 1.2f), new(9, 5, 9)), (new(1.5f, 0, -9), new(9, 5, 9)), (new(-9, 0, -9), new(-4, 1.2f, 9)),
    ];

    private readonly CameraArm _arm = new();
    private Vector3 _eyes = new(0, 1.6f, 0);
    private float _turn;
    private float _largest;

    private void Look((Vector3 Low, Vector3 High)[] walls, float behind = Behind)
    {
        var before = _arm.Distance;
        var (sin, cos) = MathF.SinCos(_turn);
        _arm.Follow(new(cos, 0, -sin), new(sin, 0, cos), Aside, behind, (way, most) => Free(walls, _eyes, way, most), Picture);
        _largest = MathF.Max(_largest, MathF.Abs(_arm.Distance - before));
        Assert.True(_arm.Distance <= Free(walls, _eyes, _arm.Way, 9) + Room, $"The camera is in a wall at the turn {_turn}.");
    }

    private static float Free((Vector3 Low, Vector3 High)[] walls, Vector3 eyes, Vector3 way, float most)
    {
        foreach (var (low, high) in walls)
        {
            var (one, two) = ((low - eyes) / way, (high - eyes) / way);
            var (near, far) = (Vector3.Min(one, two), Vector3.Max(one, two));
            var enters = MathF.Max(near.X, MathF.Max(near.Y, near.Z));
            if (enters > 0 && enters < MathF.Min(far.X, MathF.Min(far.Y, far.Z)))
            {
                most = MathF.Min(most, MathF.Max(0, enters - Room));
            }
        }
        return most;
    }

    private void Begin((Vector3 Low, Vector3 High)[] walls, float turn = 0)
    {
        _turn = turn;
        Look(walls);
        _largest = 0;
    }

    [Fact]
    public void With_room_the_camera_is_behind_the_right_shoulder()
    {
        Begin([]);
        var place = _arm.Way * _arm.Distance;
        Assert.Equal(Aside, place.X, 3);
        Assert.Equal(Behind, place.Z, 3);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(-1)]
    public void A_turn_in_a_pit_never_moves_the_camera_in_a_jump(int side)
    {
        Begin(Pit);
        for (; MathF.Abs(_turn) < MathF.Tau * 2; _turn += side * Turning)
        {
            Look(Pit);
        }
        Assert.True(_largest < LargestStep, $"{_largest} m in one picture.");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(MathF.PI / 2)]
    [InlineData(-MathF.PI / 2)]
    public void A_walk_past_a_corner_never_moves_the_camera_in_a_jump(float turn)
    {
        (Vector3, Vector3)[] corner = [(new(-0.8f, 0, 0.7f), new(4, 5, 4))];
        _eyes.X = -6;
        Begin(corner, turn);
        for (; _eyes.X < 8; _eyes.X += 1.8f * Picture)
        {
            Look(corner);
        }
        Assert.True(_largest < LargestStep, $"{_largest} m in one picture.");
    }

    [Fact]
    public void Beside_a_wall_the_camera_goes_behind_the_body_and_stays_far()
    {
        (Vector3, Vector3)[] wall = [(new(0.7f, 0, -9), new(4, 5, 9))];
        Begin(wall);
        for (var i = 0; i < 60; i++)
        {
            Look(wall);
        }
        Assert.True(_arm.Distance > 1.9f, $"{_arm.Distance} m");
    }

    [Fact]
    public void The_camera_comes_softly_to_the_eyes_and_goes_back()
    {
        Begin([]);
        for (var i = 0; i < 30; i++)
        {
            Look([], 0);
        }
        Assert.True(_arm.Distance < 0.01f);
        for (var i = 0; i < 60; i++)
        {
            Look([]);
        }
        Assert.True(_arm.Distance > 3, $"{_arm.Distance} m");
        Assert.True(_largest < 0.9f, $"{_largest} m in one picture.");
    }

    // With a rock at the right shoulder too, the camera also goes to the side. That is not a turn of the player.
    [Theory]
    [InlineData(2)]
    [InlineData(0.1f)]
    public void A_body_that_comes_out_of_a_boulder_does_not_make_the_camera_jump(float shoulder)
    {
        Begin([]);
        (Vector3, Vector3)[] boulder = [(new(-2, 0, 0.2f), new(2, 4, 4)), (new(shoulder, 0, -4), new(4, 4, 4))];
        for (var i = 0; i < 12; i++)
        {
            var before = _arm.Distance;
            _arm.Follow(Vector3.UnitX, Vector3.UnitZ, Aside, Behind, (way, most) => Free(boulder, _eyes, way, most), Picture);
            Assert.True(before - _arm.Distance < 0.31f, $"{before} m, then {_arm.Distance} m.");
        }
        Assert.True(_arm.Distance < 0.1f, $"{_arm.Distance} m");
    }

    [Fact]
    public void A_very_fast_turn_to_a_wall_never_shows_the_inside_of_it()
    {
        Begin(Pit, MathF.PI);
        _turn = 0;
        Look(Pit);
        Assert.True(_arm.Distance <= Free(Pit, _eyes, _arm.Way, 9) + 0.001f);
    }

    [Fact]
    public void The_first_picture_is_already_right()
    {
        Begin([]);
        _arm.Restart();
        Look(Pit);
        var first = _arm.Distance;
        Look(Pit);
        Assert.Equal(first, _arm.Distance, 2);
    }

    [Fact]
    public void A_near_body_is_gone_before_the_camera_is_in_its_hair()
    {
        Assert.Equal(1, CameraArm.Shown(Behind));
        Assert.Equal(1, CameraArm.Shown(1.5f));
        Assert.InRange(CameraArm.Shown(0.9f), 0.3f, 0.8f);
        Assert.Equal(0, CameraArm.Shown(0.5f));
    }
}
