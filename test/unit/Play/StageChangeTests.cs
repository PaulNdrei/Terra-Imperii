using Terra.Play.Build;
using Xunit;

namespace Terra.Play.Tests;

/// <summary>A building goes softly from one stage of its work to the next one.</summary>
public sealed class StageChangeTests
{
    private const float Frame = 1 / 30f;

    [Fact]
    public void A_building_that_was_there_shows_at_once()
    {
        var change = new StageChange();
        change.Go(4);
        Assert.Equal((4, 1f, StageChange.None), (change.Now, change.Risen, change.Before));
        Assert.True(change.IsDone);
    }

    [Theory]
    [InlineData(1, 2)]
    [InlineData(3, 4)]
    [InlineData(4, 3)]
    [InlineData(1, StageChange.None)]
    public void Nothing_jumps_in_a_change(int from, int to)
    {
        var change = new StageChange();
        change.Go(from);
        change.Go(to);
        var last = Parts(change);
        for (var frame = 0; !change.IsDone; frame++)
        {
            Assert.True(frame < 300, "The change has no end.");
            change.Follow(Frame);
            var now = Parts(change);
            for (var stage = 0; stage < now.Length; stage++)
            {
                Assert.InRange(MathF.Abs(now[stage] - last[stage]), 0, 0.06f);
            }

            // Something always stands there: a new part is whole before the old one goes.
            Assert.True(to < from || now[from] == 1 || now[to] == 1);
            last = now;
        }
        Assert.Equal(to == StageChange.None ? 0 : 1, last.Sum());
    }

    [Fact]
    public void A_stage_that_comes_in_a_change_waits_for_its_end()
    {
        var change = new StageChange();
        change.Go(1);
        change.Go(2);
        change.Follow(Frame);
        change.Go(3);
        change.Go(4);
        Assert.Equal((2, 1), (change.Now, change.Before));
        for (var frame = 0; frame < 300; frame++)
        {
            change.Follow(Frame);
        }

        // The game was fast, so stage 3 is already old news.
        Assert.Equal((4, StageChange.None, 1f), (change.Now, change.Before, change.Risen));
    }

    [Fact]
    public void A_demolition_is_not_late()
    {
        // The people see the walls go down at once, and not after the stakes and the piles grew inside.
        var change = new StageChange();
        change.Go(4);
        change.Go(3);
        change.Follow(1);
        Assert.InRange(change.Left, 0, 0.5f);
        change.Follow(1);
        Assert.True(change.IsDone);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(0.8f)]
    [InlineData(2.6f)]
    public void The_end_takes_all_parts_away_together(float later)
    {
        var change = new StageChange();
        change.Go(2);
        change.Go(3);
        change.Follow(later);
        change.Go(StageChange.None);
        var (last, stages) = (Parts(change), new[] { change.Before, change.Now });
        for (var seconds = 0f; !change.IsDone; seconds += Frame)
        {
            Assert.True(seconds < 1.6f, "It stands too long.");
            change.Follow(Frame);
            Assert.All(Parts(change).Zip(last), part => Assert.InRange(part.Second - part.First, 0, 0.06f));
            Assert.True(change.Now == StageChange.None || stages.Contains(change.Now));
            last = Parts(change);
        }
        Assert.Equal(0, Parts(change).Sum());
    }

    [Fact]
    public void A_long_frame_does_not_leave_a_change_half_done()
    {
        var change = new StageChange();
        change.Go(1);
        change.Go(2);
        change.Follow(60);
        change.Follow(60);
        Assert.True(change.IsDone);
        Assert.Equal(2, change.Now);
    }

    // How much of each stage stands.
    private static float[] Parts(StageChange change)
    {
        var parts = new float[5];
        if (change.Before != StageChange.None)
        {
            parts[change.Before] = change.Left;
        }
        if (change.Now != StageChange.None)
        {
            parts[change.Now] = change.Risen;
        }
        return parts;
    }
}
