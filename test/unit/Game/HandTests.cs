using System.Numerics;
using Terra.Game.People;
using Xunit;

namespace Terra.Game.Tests;

/// <summary>A hand closes around the thing that it holds, slowly, and the eyes of the dead stay shut.</summary>
public sealed class HandTests
{
    private static readonly Quaternion Fist = Quaternion.CreateFromYawPitchRoll(0.2f, 0.3f, 1.4f);

    [Theory]
    [InlineData("Walk", Tool.Hammer, LeftHand.None, Grips.Right)]
    [InlineData("Take", Tool.Hammer, LeftHand.None, Grips.Right)] // a worker drinks with the hammer in the hand
    [InlineData("Put", Tool.Bucket, LeftHand.None, Grips.Right)]
    [InlineData("WalkTool", Tool.Spear, LeftHand.LargeShield, Grips.Right | Grips.Left)]
    [InlineData("IdleTool", Tool.Spear, LeftHand.SmallShield, Grips.Right | Grips.Left)]
    [InlineData("Idle", Tool.None, LeftHand.Bow, Grips.Left)]
    [InlineData("Walk", Tool.None, LeftHand.None, Grips.None)]
    public void A_hand_closes_around_what_it_holds(string clip, Tool tool, LeftHand left, object closed) =>
        Assert.Equal((Grips)closed, Person.Closed(ClipOf(clip), View(tool, left)));

    [Fact]
    public void Combat_and_loads_have_their_own_hands()
    {
        Assert.Equal(Grips.None, Person.Closed(ClipOf("CutRight", fights: true), View(Tool.Gladius, LeftHand.LargeShield)));
        Assert.Equal(Grips.None, Person.Closed(ClipOf("CarryArms"), View(Tool.Hammer) with { Load = Load.Basket }));
    }

    [Fact]
    public void The_fingers_close_slowly_when_the_animation_changes()
    {
        var (before, pose) = (new Pose(), new Pose());
        before.Read(ClipOf("Put"), 0);
        pose.Read(ClipOf("Walk"), 0, Grips.Right, ClipOf("WalkTool", Fist));
        Assert.Equal(1, Same(Fist, pose.Turns[Bones.RightFingers]), 3);
        pose.Blend(before, 0.9f);
        Assert.InRange(Same(Quaternion.Identity, pose.Turns[Bones.RightFingers]), 0.98f, 0.99999f);
        Assert.Equal(Quaternion.Identity, pose.Turns[Bones.LeftFingers]);
    }

    [Fact]
    public void The_left_hand_is_the_mirror_of_the_right_one()
    {
        var pose = new Pose();
        pose.Read(ClipOf("Idle"), 0, Grips.Left, ClipOf("WalkTool", Fist));
        Assert.Equal(new Quaternion(Fist.X, -Fist.Y, -Fist.Z, Fist.W), pose.Turns[Bones.LeftFingers]);
        Assert.Equal(Quaternion.Identity, pose.Turns[Bones.RightFingers]);
    }

    [Theory]
    [InlineData("Sleep", 0.1f, true)]
    [InlineData("Die", 1, true)]
    [InlineData("Die", 0.3f, false)]
    [InlineData("Idle", 1, false)]
    public void The_eyes_stay_shut_in_bed_and_after_death(string clip, float moment, bool closed) =>
        Assert.Equal(closed, Person.HasEyesClosed(ClipOf(clip), moment));

    private static PersonView View(Tool tool, LeftHand left = LeftHand.None) =>
        new(1, default, 0, null!, Move.Idle, null, tool, Load.None, left);

    private static Clip ClipOf(string name, Quaternion? turn = null, bool fights = false)
    {
        var clip = new Clip(name, 1, true, 0, 2) { Fights = fights };
        Array.Fill(clip.Turns, turn ?? Quaternion.Identity);
        return clip;
    }

    private static float Same(Quaternion a, Quaternion b) => MathF.Abs(Quaternion.Dot(a, Quaternion.Normalize(b)));
}
