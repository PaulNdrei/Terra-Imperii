using Terra.Play.Maps;
using Terra.Play.Maps.Drawing;
using Terra.Play.Words;
using Terra.Sim.Terrain;
using Xunit;

namespace Terra.Play.Tests;

public sealed class MapTests
{
    [Fact]
    public void The_home_of_rome_is_the_first_real_place()
    {
        Assert.Equal("latium", RealPlaces.Names[0]);
        Assert.Equal(NewGame.Maps.Order(), RealPlaces.Names.Order());
    }

    // A new map needs its two texts, and `bun run maps` makes its pictures.
    [Fact]
    public void Each_real_place_has_its_pictures_and_its_words()
    {
        foreach (var name in RealPlaces.Names)
        {
            Assert.All(RealPlaces.Styles.SelectMany(style => (byte[][])[RealPlaces.MapOf(name, style), RealPlaces.PictureOf(name, style)]), file => Assert.True(file.AsSpan().StartsWith("RIFF"u8), $"{name} has no picture. Run: bun run maps --pictures"));
            Assert.All(Texts.Languages, language => Assert.All((string[])[$"place.{name}", $"place.{name}.help"], key => Assert.True(Texts.Load(language).Has(key), key)));
        }
        Assert.Empty(RealPlaces.PictureOf("atlantis", MapStyle.Atlas));
        Assert.Empty(RealPlaces.MapOf("atlantis", MapStyle.Atlas));
    }
}
