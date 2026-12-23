using Terra.Play.Pictures;
using Xunit;

namespace Terra.Play.Tests;

public sealed class LetterTests
{
    [Fact]
    public void A_broken_value_gives_the_normal_size()
    {
        Assert.All((string[])["", "Huge", "2", "large"], value => Assert.Equal(LetterSize.Normal, LetterSizes.Read(value)));
        Assert.All(Enum.GetValues<LetterSize>(), size => Assert.Equal(size, LetterSizes.Read(size.ToString())));
    }

    [Theory]
    [InlineData(1280, 720, LetterSize.Large, 1.2)]
    [InlineData(1600, 900, LetterSize.VeryLarge, 1.5)]
    [InlineData(1920, 1080, LetterSize.VeryLarge, 1.8)]
    [InlineData(1366, 768, LetterSize.Large, 1.2)]
    [InlineData(2560, 1600, LetterSize.VeryLarge, 2.4)]
    [InlineData(1024, 700, LetterSize.Normal, 1)]
    public void A_window_shows_the_largest_letters_that_leave_room_for_all_panels(int width, int height, LetterSize largest, double pixels)
    {
        Assert.Equal(largest, LetterSizes.Shown(LetterSize.VeryLarge, width, height));
        Assert.Equal(pixels, LetterSizes.Pixels(LetterSize.VeryLarge, width, height), 3);
        Assert.Equal(LetterSize.Normal, LetterSizes.Shown(LetterSize.Normal, width, height));
    }
}
