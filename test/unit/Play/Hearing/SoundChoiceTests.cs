using Terra.Play.Hearing;
using Xunit;

namespace Terra.Play.Tests.Hearing;

public sealed class SoundChoiceTests
{
    [Fact]
    public void The_loudness_is_the_same_after_a_restart()
    {
        Dictionary<string, string> file = [];
        var choice = new SoundChoice(80, 0, 100, 35);
        choice.Write(file.Add);
        Assert.Equal(choice, SoundChoice.Read(key => file[key]));
    }

    [Theory]
    [InlineData("")]
    [InlineData("loud")]
    [InlineData("-5")]
    [InlineData("101")]
    [InlineData("99999999999")]
    public void A_broken_value_gives_the_full_loudness(string value) => Assert.Equal(new SoundChoice(), SoundChoice.Read(_ => value));

    [Fact]
    public void Zero_is_silence_and_the_full_loudness_changes_nothing()
    {
        Assert.Equal((-80, 0), (SoundChoice.Decibels(0), SoundChoice.Decibels(100)));
        Assert.InRange(SoundChoice.Decibels(50), -11, -9);
        Assert.All(Enumerable.Range(1, 100), loud => Assert.True(SoundChoice.Decibels(loud) > SoundChoice.Decibels(loud - 1)));
    }
}
