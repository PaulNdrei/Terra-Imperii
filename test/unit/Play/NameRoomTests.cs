using Terra.Play.Panels;
using Xunit;

namespace Terra.Play.Tests;

/// <summary>The names of the players share what the top bar has left.</summary>
public class NameRoomTests
{
    [Fact]
    public void NamesStayWholeWhenTheyHaveRoom() =>
        Assert.True(NameRoom.Longest([40, 60], 100, 26) >= 60);

    [Fact]
    public void OnlyALongNameLosesItsEnd() =>
        Assert.Equal(70, NameRoom.Longest([30, 120], 100, 26));

    [Fact]
    public void LongNamesShareTheRoomOfAShortOne() =>
        Assert.Equal(45, NameRoom.Longest([90, 10, 80], 100, 26));

    [Fact]
    public void ANameNeverGetsTooShortToKnow() =>
        Assert.Equal(26, NameRoom.Longest([90, 90, 90], 30, 26));
}
