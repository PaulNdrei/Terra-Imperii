using Terra.Play.Hearing;
using Xunit;

namespace Terra.Play.Tests.Hearing;

public sealed class VoicesTests
{
    private const int Most = VoiceLimit.Most;
    private const int MostSmall = VoiceLimit.MostSmall;

    private sealed record Noise(float Far, int Ends = 0, bool IsSmall = false);

    private static Voices<Noise> Empty() => new(Most, MostSmall, noise => noise.Far);

    // It returns the sound that lost its place, or the new one when there is no place for it.
    private static Noise? Play(Voices<Noise> voices, Noise noise)
    {
        if (!voices.HasRoom(noise.Far, noise.IsSmall, out var loser))
        {
            return noise;
        }
        voices.Begin(noise, noise.IsSmall);
        return loser;
    }

    [Fact]
    public void In_a_town_with_100_people_only_the_nearest_24_sounds_play()
    {
        var voices = Empty();
        var random = new Random(5);
        List<Noise> playing = [];
        var most = 0;
        for (var tick = 0; tick < 600; tick++)
        {
            foreach (var over in playing.Where(noise => noise.Ends <= tick).ToList())
            {
                voices.End(over);
                playing.Remove(over);
            }
            foreach (var person in Enumerable.Range(0, 100).Where(person => (tick + person) % 9 == 0 || random.Next(4) == 0))
            {
                var noise = new Noise(person + random.NextSingle(), tick + 7);
                var lost = Play(voices, noise);
                playing.Add(noise);
                if (lost is not null)
                {
                    playing.Remove(lost);
                    Assert.True(lost.Far >= playing.Max(other => other.Far));
                }
                most = Math.Max(most, voices.Count);
                Assert.Equal(playing.Count, voices.Count);
            }
        }
        Assert.Equal(Most, most);
        Assert.Equal(24, Most);
    }

    [Fact]
    public void The_steps_of_a_crowd_leave_room_for_the_work()
    {
        var voices = Empty();
        for (var i = 0; i < 100; i++)
        {
            Play(voices, new(10 + (i % 7), i, true));
        }
        Assert.Equal(MostSmall, voices.Count);
        Assert.Equal(10, Play(voices, new(5, IsSmall: true))!.Far);
        Assert.Null(Play(voices, new(80)));
        Assert.Equal(MostSmall + 1, voices.Count);
    }

    [Fact]
    public void A_river_takes_the_place_of_the_farthest_hammer_and_never_loses_it()
    {
        var voices = Empty();
        for (var i = 1; i <= Most; i++)
        {
            Assert.Null(Play(voices, new(i)));
        }
        var river = new Noise(500);
        Assert.Equal(Most, voices.Hold(river)!.Far);
        Assert.Null(voices.Hold(river));
        Assert.Equal(Most, voices.Count);
        Assert.Equal(Most - 1, Play(voices, new(0.5f))!.Far);
        Assert.Equal(Most, voices.Count);
        voices.End(river);
        Assert.Null(Play(voices, new(90)));
    }
}
