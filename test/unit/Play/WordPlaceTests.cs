using Terra.Play.Panels;
using Xunit;

namespace Terra.Play.Tests;

/// <summary>Words over the world find a place that no panel has.</summary>
public class WordPlaceTests
{
    [Fact]
    public void WordsStandInTheMiddleWhenNothingIsThere() =>
        Assert.Equal(400, WordPlace.Beside(1000, 200, 100, 900));

    [Fact]
    public void WordsMoveOnlyAsFarAsAPageNeeds()
    {
        Assert.Equal(550, WordPlace.Beside(1000, 200, 550, 900));
        Assert.Equal(300, WordPlace.Beside(1000, 200, 100, 500));
    }

    [Fact]
    public void WordsWithNoRoomBetweenTwoPanelsSaySo() =>
        Assert.Null(WordPlace.Beside(1000, 200, 600, 750));

    [Fact]
    public void AMessageStandsAboveEachPanelThatItWouldTouch()
    {
        // The keys of a led body on the left, a high plate on the right, and a message in the middle.
        PanelBox[] panels = [new(14, 520, 560), new(820, 1050, 480)];
        Assert.Equal(40, WordPlace.Below(600, 450, 620, panels));
        Assert.Equal(120, WordPlace.Below(600, 450, 830, panels));
        Assert.Equal(0, WordPlace.Below(600, 540, 700, panels));
    }
}
