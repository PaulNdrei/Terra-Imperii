using Terra.Play.Sight;
using Terra.Sim.Core;
using Terra.Sim.Sight;
using Terra.Sim.Tests;
using Xunit;

namespace Terra.Play.Tests.Sight;

public sealed class SightPictureTests
{
    private static (SmallTown Town, Entity Person, SightPicture Picture) Start(Vision vision)
    {
        var town = new SmallTown(110);
        var person = town.Puppet(12, 55);
        Sights.Begin(town.World, vision);
        return (town, person, new(town.World));
    }

    private static (byte Seen, byte Known) At(SightPicture picture, int c, int r) =>
        (picture.Pixels[(((r / 4 * picture.Width) + (c / 4)) * 4) + 1], picture.Pixels[(((r / 4 * picture.Width) + (c / 4)) * 4) + 3]);

    [Theory]
    [InlineData(true, true, 0, 255)]
    [InlineData(false, true, 0, 0)]
    [InlineData(false, false, 0, 0)]
    public void Far_land_is_pale_or_paper_and_the_land_around_a_person_is_clear(bool isMapKnown, bool hasFog, byte seen, byte known)
    {
        var (_, _, picture) = Start(new(isMapKnown, hasFog));
        Assert.Equal((255, 255), At(picture, 12, 55));
        Assert.Equal((seen, known), At(picture, 100, 100));
    }

    [Fact]
    public void The_picture_never_shows_a_part_of_a_square_that_the_rules_hide()
    {
        var (town, _, picture) = Start(new(false, true));
        for (var i = 0; i < 27 * 27; i++)
        {
            var (c, r) = (i % 27, i / 27);
            if (Sights.Of(town.World, 0, SmallTown.At((c * 4) + 1, (r * 4) + 1)) == View.Unknown)
            {
                // The four corners of the square.
                Assert.All([(0, 0), (4, 0), (0, 4), (4, 4)], ((int C, int R) corner) =>
                    Assert.Equal((0, 0), At(picture, (c * 4) + corner.C, (r * 4) + corner.R)));
            }
        }
    }

    [Theory]
    [InlineData(false, 0)]
    [InlineData(true, 255)]
    public void The_edge_of_the_map_is_never_clear_because_the_land_goes_on_outside(bool isMapKnown, byte known)
    {
        var (town, person, _) = Start(new(isMapKnown, true));
        town.World.Set(person, SmallTown.At(1, 55));
        town.Run(2 * SightSystem.Round);
        Assert.Equal((0, known), At(new(town.World), 0, 55));
    }

    [Fact]
    public void An_edge_that_moves_never_jumps()
    {
        var (town, person, picture) = Start(new(false, true));
        for (var look = 0; look < 12; look++)
        {
            town.World.Set(person, SmallTown.At(12 + (Math.Min(look, 8) * 3), 55));
            town.Run(SightSystem.Round);
            var before = picture.Pixels.ToArray();
            picture.Follow(town.World);
            for (var i = 0; i < before.Length; i += 2)
            {
                Assert.Equal(before[i + 1], picture.Pixels[i]);
                Assert.InRange(Math.Abs(picture.Pixels[i + 1] - picture.Pixels[i]), 0, 129);
            }
        }
        Assert.False(picture.Follow(town.World));
    }
}
