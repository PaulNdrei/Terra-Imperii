using Terra.Play.Maps;
using Terra.Play.Setup;
using Terra.Play.Words;
using Terra.Sim.Core;
using Terra.Sim.Terrain;
using Xunit;

namespace Terra.Play.Tests.Setup;

public sealed class LandSizeTests
{
    public static TheoryData<string> Places => [GameSetup.NewLand, .. RealPlaces.Names];

    [Theory]
    [MemberData(nameof(Places))]
    public void The_size_is_the_one_of_the_map(string place)
    {
        var world = NewGame.Create(place == GameSetup.NewLand ? GameChoices.Land(7) : GameChoices.At(place), []);
        Assert.Equal(world.All<Land>()[0].Component.Columns * Land.CellSize / 1000, LandSize.Of(place).Metres);
    }

    // A normal adult with free hands goes 2.3 m in a second.
    [Theory]
    [InlineData("new", "en", "Small land: about 6 minutes to walk across")]
    [InlineData("latium", "en", "Large land: about 11 minutes to walk across")]
    [InlineData("new", "es", "Tierra pequeña: unos 6 minutos para cruzarla a pie")]
    [InlineData("latium", "es", "Tierra grande: unos 11 minutos para cruzarla a pie")]
    public void The_player_reads_the_size_in_plain_words(string place, string language, string words) =>
        Assert.Equal(words, LandSize.Of(place).Say(Texts.Load(language)));
}
