using Terra.Play.Hearing;
using Xunit;

namespace Terra.Play.Tests.Hearing;

public sealed class BeatTests
{
    private const float Picture = 1 / 60f;

    // The seconds of the clock on the wall at which the beat falls, while a person works for some time.
    private static List<double> Moments(Beat beat, double motion, int speed, double seconds)
    {
        List<double> moments = [];
        for (var i = 1; i * Picture < seconds; i++)
        {
            if (beat.Falls((i - 1) * Picture * speed / motion, i * Picture * speed / motion, motion, speed))
            {
                moments.Add(i * Picture);
            }
        }
        return moments;
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(4)]
    public void The_strongest_moment_of_a_sound_meets_the_hit_at_each_speed(int speed)
    {
        const float lead = 0.3f;
        var moments = Moments(new(0, lead), 2.4, speed, 12);
        Assert.Equal(5 * speed, moments.Count);
        Assert.All(moments, at => Assert.Equal(0, Math.IEEERemainder((at + lead) * speed / 2.4, 1), 0.06));
    }

    [Fact]
    public void A_beat_with_no_numbers_falls_once_at_each_hit() => Assert.Equal(5, Moments(new(), 2, 1, 10.5).Count);

    [Fact]
    public void Two_hands_pull_a_rope_two_times_in_one_motion() =>
        Assert.Equal(8, Moments(new(0.1f, 0, 2), 2, 1, 8).Count);

    [Fact]
    public void A_motion_that_stands_still_or_starts_again_makes_no_sound()
    {
        Assert.False(new Beat(0.5f).Falls(0.5, 0.5));
        Assert.False(new Beat(0.5f).Falls(0.9, 0.1));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(4)]
    public void At_a_high_speed_the_ear_gets_the_normal_rhythm(int speed)
    {
        var rhythm = new Rhythm();
        var heard = Moments(new(), 0.84, speed, 30).Where(_ => rhythm.Next(speed)).ToList();
        Assert.InRange(heard.Count, 34, 36);
        Assert.All(heard.Zip(heard.Skip(1)), pair => Assert.True(pair.Second - pair.First > 0.8));
    }
}
