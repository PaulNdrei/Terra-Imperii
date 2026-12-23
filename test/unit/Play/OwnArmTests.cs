using System.Numerics;
using Terra.Play.Work;
using Xunit;

namespace Terra.Play.Tests;

public sealed class OwnArmTests
{
    private static readonly Vector3 RestShoulder = new(0.169f, 1.307f, -0.050f);
    private static readonly Vector3 RestElbow = new(0.419f, 1.307f, -0.055f);

    // Half of the picture at one metre: 62 degrees high, and 21:9 wide.
    private const float High = 0.601f;
    private const float Wide = High * 21 / 9;
    private const float Near = 0.06f;
    private const float Sleeve = 0.08f;

    [Fact]
    public void The_upper_arm_goes_from_the_shoulder_to_the_elbow_and_keeps_its_thickness()
    {
        var (shoulder, elbow) = (new Vector3(0.2f, 1.4f, 0), new Vector3(0.35f, 1.3f, 0.45f));
        var move = OwnArm.Upper(RestShoulder, RestElbow, Quaternion.CreateFromYawPitchRoll(0.4f, -0.8f, 0.3f), shoulder, elbow);
        Assert.Equal(0, Vector3.Distance(shoulder, Vector3.Transform(RestShoulder, move)), 4);
        Assert.Equal(0, Vector3.Distance(elbow, Vector3.Transform(RestElbow, move)), 4);
        Assert.Equal(Sleeve, Vector3.TransformNormal(new(0, Sleeve, 0), move).Length(), 4);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void The_open_end_of_the_sleeve_is_never_in_the_picture(bool isLeft)
    {
        var shoulder = OwnArm.Shoulder(isLeft);

        // An elbow is never nearer to the eyes than 30 cm. From each such place the arm must leave at a border, and never come through the glass of the camera.
        var side = isLeft ? -1 : 1;
        Assert.All(
            from x in Enumerable.Range(-1, 7)
            from y in Enumerable.Range(-6, 9)
            from z in Enumerable.Range(3, 5)
            select new Vector3(side * x * 0.1f, y * 0.1f, -z * 0.1f),
            elbow =>
            {
                var share = (shoulder.Z + Near) / (shoulder.Z - elbow.Z);
                var glass = Vector3.Lerp(shoulder, elbow, share);
                var (aside, down) = (MathF.Abs(glass.X) - (Near * Wide), MathF.Abs(glass.Y) - (Near * High));
                Assert.True(Math.Max(aside, down) > Sleeve, $"An elbow at {elbow} crosses the glass at {glass}.");
            });
        Assert.True(shoulder.Z > 0, "The shoulder is behind the camera.");
    }
}
