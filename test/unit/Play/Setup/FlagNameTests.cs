using Terra.Play.Maps;
using Terra.Play.Setup;
using Terra.Sim.Terrain;
using Xunit;

namespace Terra.Play.Tests.Setup;

public sealed class FlagNameTests
{
    // The smallest map of the page, and the widest name in the two languages with its outline.
    private const double Side = 314;
    private const double Widest = 96;

    private static void IsClear((double X, double Y, double Width)[] flags)
    {
        var names = FlagNames.Of(flags, Side);
        Box[] poles = [.. flags.Select(flag => FlagNames.FlagAt(flag.X, flag.Y))];
        foreach (var (at, name) in names.Index())
        {
            Assert.InRange(name.Left, 0, Side - flags[at].Width);
            Assert.InRange(name.Top, 0, Side - FlagNames.Line);
            Assert.DoesNotContain(poles, name.Meets);
            Assert.DoesNotContain(names.Where((_, other) => other != at), name.Meets);
        }
    }

    [Fact]
    public void A_name_is_below_its_flag_when_there_is_room()
    {
        var name = FlagNames.Of([(150, 150, 40)], Side)[0];
        Assert.Equal((130, 170), (name.Left, name.Right));
        Assert.True(name.Top > 150);
    }

    [Theory]
    [InlineData(150, 150, 152, 193)]
    [InlineData(150, 193, 150, 150)]
    [InlineData(20, 150, 20, 193)]
    [InlineData(150, 305, 110, 305)]
    [InlineData(290, 40, 290, 80)]
    public void No_flag_and_no_name_covers_a_name(double x, double y, double otherX, double otherY) =>
        IsClear([(x, y, Widest), (otherX, otherY, 30)]);

    [Fact]
    public void The_names_are_clear_on_each_real_place()
    {
        foreach (var name in RealPlaces.Names)
        {
            var land = LandPreview.Of(GameChoices.At(name), 20);
            IsClear([(land.Neighbor!.Value.East * Side, land.Neighbor.Value.South * Side, Widest), (land.Mine.East * Side, land.Mine.South * Side, 40)]);
        }
    }
}
