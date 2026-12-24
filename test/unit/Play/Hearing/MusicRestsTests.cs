using Terra.Play.Hearing;
using Xunit;

namespace Terra.Play.Tests.Hearing;

public sealed class MusicRestsTests
{
    [Fact]
    public void Each_second_piece_has_two_to_three_minutes_of_silence_after_it()
    {
        var rests = new MusicRests(new Random(3).NextDouble);
        for (var pair = 0; pair < 100; pair++)
        {
            Assert.InRange(rests.AfterPiece(), 10, 20);
            Assert.InRange(rests.AfterPiece(), 120, 180);
        }
    }

    [Fact]
    public void An_hour_has_several_long_rests_and_still_more_music_than_silence()
    {
        var rests = new MusicRests(new Random(5).NextDouble);
        var (music, silence, longOnes) = (0.0, 0.0, 0);
        while (music + silence < 3600)
        {
            // The mean length of a piece.
            music += 160;
            var rest = rests.AfterPiece();
            silence += rest;
            longOnes += rest > 120 ? 1 : 0;
        }
        Assert.InRange(longOnes, 5, 9);
        Assert.True(music > silence);
    }
}
