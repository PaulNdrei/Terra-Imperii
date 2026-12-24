using Terra.Play.Falls;
using Terra.Sim.Core;
using Terra.Sim.Forests;
using Xunit;

namespace Terra.Play.Tests;

public sealed class TreeFallTests
{
    [Theory]
    [InlineData(1.0f)]
    [InlineData(1.4f)]
    [InlineData(1.9f)]
    public void ATreeLeansFallsFasterAndFasterAndLiesStill(float rest)
    {
        var fall = new TreeFall(rest);
        Assert.Equal(0, fall.At(0));
        Assert.InRange(fall.At(TreeFall.Breaks), 0.03f, 0.12f);
        Assert.InRange(fall.At(TreeFall.Lands - 0.05f), rest - 0.25f, rest);
        var (early, late) = (fall.At(2.7f) - fall.At(2.6f), fall.At(3.5f) - fall.At(3.4f));
        Assert.True(late > early * 2, $"{early} {late}");
        Assert.InRange(fall.At(TreeFall.BranchesGo), rest - 0.05f, rest + 0.05f);
        Assert.Equal(fall.At(5.9f), fall.At(TreeFall.LogsLie), 0.01f);
        for (var now = 0f; now < TreeFall.Ends; now += 0.01f)
        {
            Assert.InRange(fall.At(now), -0.01f, rest + 0.2f);
        }
    }

    [Theory]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    public void TheLogsRollOneAfterAnotherAndLieStillBeforeThePileComes(int logs)
    {
        for (var log = 0; log < logs; log++)
        {
            Assert.Equal(0, TreeFall.Way(log, logs, TreeFall.Rolls));
            Assert.Equal(1, TreeFall.Way(log, logs, TreeFall.LogsLie - 0.1f));
            var start = Enumerable.Range(0, 300).Select(i => TreeFall.Rolls + (i * 0.01f)).First(now => TreeFall.Way(log, logs, now) > 0);
            Assert.True(log == 0 || TreeFall.Way(log - 1, logs, start) > 0.1f);
        }
    }

    [Fact]
    public void TheLogsComeWhenThePictureShowsTheTrunkOnTheGround() =>
        Assert.Equal(TreeFall.LogsLie, Falling.Ticks / (float)World.TicksPerSecond);
}
