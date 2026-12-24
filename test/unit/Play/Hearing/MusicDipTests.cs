using Terra.Play.Hearing;
using Xunit;

namespace Terra.Play.Tests.Hearing;

public sealed class MusicDipTests
{
    private const float Picture = 1 / 60f;

    private static List<float> Hear(MusicDip dip, float seconds) =>
        [.. Enumerable.Range(0, (int)MathF.Round(seconds / Picture)).Select(_ => dip.Update(Picture))];

    [Fact]
    public void The_music_goes_down_in_half_a_second_and_comes_back_in_three()
    {
        var dip = new MusicDip();
        dip.Call(10, MusicDip.Fanfare);
        var down = Hear(dip, 0.55f);
        Assert.InRange(down[14], MusicDip.Fanfare * 0.6f, MusicDip.Fanfare * 0.4f);
        Assert.Equal(MusicDip.Fanfare, down[^1], 0.01);
        Assert.All(Hear(dip, 9.4f), level => Assert.Equal(MusicDip.Fanfare, level, 0.01));
        Assert.True(dip.IsUnderCall);
        var up = Hear(dip, 3.2f);
        Assert.False(dip.IsUnderCall);
        Assert.InRange(up[90], MusicDip.Fanfare * 0.6f, MusicDip.Fanfare * 0.4f);
        Assert.Equal(0, up[^1], 0.01);
        Assert.All(up.Zip(up.Skip(1)), pair => Assert.True(pair.Second >= pair.First));
    }

    [Fact]
    public void A_horn_takes_about_half_of_the_loudness_and_a_fanfare_almost_all()
    {
        // The ear hears 10 decibels less as half as loud.
        Assert.InRange(MusicDip.Horn, -11, -9);
        Assert.InRange(MusicDip.Fanfare, -40, -25);
    }

    [Fact]
    public void The_music_waits_for_the_end_of_the_last_call()
    {
        var dip = new MusicDip();
        dip.Call(4, MusicDip.Horn);
        Hear(dip, 3);
        dip.Call(6, MusicDip.Horn);
        Assert.All(Hear(dip, 5.9f), level => Assert.Equal(MusicDip.Horn, level, 0.01));
        Assert.True(Hear(dip, 1)[^1] > MusicDip.Horn);
    }

    [Fact]
    public void The_strongest_of_two_calls_counts_while_it_sounds()
    {
        var dip = new MusicDip();
        dip.Call(4, MusicDip.Fanfare);
        dip.Call(12, MusicDip.Horn);
        Assert.Equal(MusicDip.Fanfare, Hear(dip, 3)[^1], 0.01);
        Assert.Equal(MusicDip.Horn, Hear(dip, 5)[^1], 0.01);
    }

    [Fact]
    public void A_call_that_ends_early_lets_the_music_come_back_softly()
    {
        var dip = new MusicDip();
        dip.Call(10, MusicDip.Fanfare);
        Hear(dip, 1);
        dip.EndCalls();
        Assert.False(dip.IsUnderCall);
        var up = Hear(dip, 3.2f);
        Assert.True(up[0] < MusicDip.Fanfare * 0.9f);
        Assert.Equal(0, up[^1], 0.01);
    }
}
