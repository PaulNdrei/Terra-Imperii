using Terra.Play.Maps;
using Terra.Play.Words;
using Terra.Sim.Core;
using Terra.Sim.Terrain;
using Xunit;

namespace Terra.Play.Tests;

public sealed class MapTests
{
    private const int Side = 96;

    [Fact]
    public void The_home_of_rome_is_the_first_real_place()
    {
        Assert.Equal("latium", RealPlaces.Names[0]);
        Assert.Equal(NewGame.Maps.Order(), RealPlaces.Names.Order());
    }

    // A new map needs its two texts, and `bun run maps` makes its picture.
    [Fact]
    public void Each_real_place_has_its_picture_and_its_words()
    {
        foreach (var name in RealPlaces.Names)
        {
            Assert.True(RealPlaces.PictureOf(name) is [0xFF, 0xD8, ..], $"{name} has no picture. Run: bun run maps");
            Assert.All(Texts.Languages, language => Assert.All((string[])[$"place.{name}", $"place.{name}.help"], key => Assert.True(Texts.Load(language).Has(key), key)));
        }
        Assert.Empty(RealPlaces.PictureOf("atlantis"));
    }

    [Fact]
    public void Each_real_place_has_its_own_ground_and_a_new_land_has_the_usual_one()
    {
        LandCharacter Of(string name) => LandCharacter.Of(NewGame.Create(GameChoices.At(name), []).All<Land>()[0].Component);
        var all = RealPlaces.Names.Select(Of).ToList();
        Assert.Equal(all.Count, all.Append(LandCharacter.New).Distinct().Count() - 1);
        Assert.Same(LandCharacter.New, LandCharacter.Of(NewGame.Create(GameChoices.Land(12), []).All<Land>()[0].Component));
        // Behind the green beside the Nile, the land is dry.
        var (nile, tiber) = (all[RealPlaces.Names.ToList().IndexOf("alexandria")], all[0]);
        Assert.Equal(1, nile.Growth(1));
        Assert.True(nile.Growth(0.5f) < tiber.Growth(0.5f) - 0.2f);
    }

    // Calm colors: the ground carries the picture, and does not shout. The old green had 72 percent.
    [Fact]
    public void No_ground_has_a_loud_color()
    {
        foreach (var look in RealPlaces.Names.Select(name => LandCharacter.Of(NewGame.Create(GameChoices.At(name), []).All<Land>()[0].Component)))
        {
            Assert.All((Tint[])[look.Lush, look.Meadow, look.Dry, look.Earth, look.Rock], color =>
            {
                var (high, low) = (Math.Max(color.Red, Math.Max(color.Green, color.Blue)), Math.Min(color.Red, Math.Min(color.Green, color.Blue)));
                Assert.InRange((high - low) / (double)high, 0, 0.55);
            });
        }
    }

    [Fact]
    public void The_picture_shows_the_sea_the_land_and_the_village_where_they_are()
    {
        var world = NewGame.Create(GameChoices.Land(12), []);
        var land = world.All<Land>()[0].Component;
        var pixels = LandPainter.Paint(world, Side);
        Assert.Equal(Side * Side * 3, pixels.Length);
        (int Red, int Green, int Blue) At(int x, int z)
        {
            var at = 3 * (((int)((long)z * Side / (land.Rows * Land.CellSize)) * Side) + (int)((long)x * Side / (land.Columns * Land.CellSize)));
            return (pixels[at], pixels[at + 1], pixels[at + 2]);
        }
        var village = At(land.Start.X, land.Start.Z);
        Assert.True(village.Red > 2 * village.Green, $"{village}");
        var (seas, fields) = (0, 0);
        for (var place = 20_000; place < 760_000; place += 20_000)
        {
            for (var other = 20_000; other < 760_000; other += 20_000)
            {
                // The edge of a ground is a mix, so only the middle of a large one counts.
                bool Around(Ground ground) => new[] { -14_000, 0, 14_000 }.All(x => new[] { -14_000, 0, 14_000 }.All(z => land.GroundAt(place + x, other + z) == ground));
                var (red, _, blue) = At(place, other);
                if (Around(Ground.Sea))
                {
                    seas++;
                    Assert.True(blue > red, $"sea at {place}, {other}");
                }
                else if (Around(Ground.Grass) && Math.Abs(place - land.Start.X) + Math.Abs(other - land.Start.Z) > 60_000)
                {
                    fields++;
                    Assert.True(red > blue, $"land at {place}, {other}");
                }
            }
        }
        Assert.True(seas > 50 && fields > 200, $"{seas} {fields}");
    }
}
