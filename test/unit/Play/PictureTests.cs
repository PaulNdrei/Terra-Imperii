using Terra.Play.Benchmark;
using Terra.Play.Pictures;
using Terra.Play.Words;
using Xunit;

namespace Terra.Play.Tests;

public sealed class PictureTests
{
    [Fact]
    public void A_choice_is_the_same_after_a_restart()
    {
        Dictionary<string, string> file = [];
        foreach (var quality in Enum.GetValues<Quality>())
        {
            foreach (var limit in PictureChoice.Limits)
            {
                var choice = new PictureChoice(quality, limit == 30, limit);
                choice.Write((key, value) => file[key] = value);
                Assert.Equal(choice, PictureChoice.Read(key => file.GetValueOrDefault(key, "")));
            }
        }
    }

    [Theory]
    [InlineData("", "", "")]
    [InlineData("Ultra", "maybe", "45")]
    [InlineData("7", "1", "-30")]
    [InlineData("0,1", "yes", "99999999999")]
    public void A_broken_or_old_file_gives_the_defaults(string quality, string screen, string limit)
    {
        Dictionary<string, string> file = new() { ["quality"] = quality, ["full_screen"] = screen, ["limit"] = limit };
        Assert.Equal(new PictureChoice(), PictureChoice.Read(key => file[key]));
    }

    [Fact]
    public void One_bad_value_does_not_take_the_good_ones_away()
    {
        Dictionary<string, string> file = new() { ["quality"] = "low", ["full_screen"] = "?", ["limit"] = "30" };
        Assert.Equal(new PictureChoice(Quality.Low, false, 30), PictureChoice.Read(key => file[key]));
    }

    [Theory]
    [InlineData(new string[0], true)]
    [InlineData(new[] { "--language=es", "--saves=C:/games" }, true)]
    [InlineData(new[] { "--robot=a.txt" }, false)]
    [InlineData(new[] { "--capture=a.png", "--language=es" }, false)]
    [InlineData(new[] { "--benchmark=1" }, false)]
    [InlineData(new[] { "--menu=1", "--robot=a.txt" }, false)]
    public void Only_the_game_of_the_player_reads_what_the_player_chose(string[] options, bool reads) =>
        Assert.Equal(reads, PictureChoice.IsOfPlayer(options));

    [Fact]
    public void Each_quality_costs_less_than_the_one_before()
    {
        var all = Enum.GetValues<Quality>().Select(Details.Of).ToList();
        foreach (var (more, less) in all.Zip(all.Skip(1)))
        {
            Assert.True(less.Pixels < more.Pixels);
            Assert.True(less.ShadowMap <= more.ShadowMap && less.ShadowReach <= more.ShadowReach);
            Assert.True(less.PlantReach < more.PlantReach && less.Grass < more.Grass);
            Assert.True(less.Smooth <= more.Smooth);
        }
        Assert.Equal((1, 1, 1), (all[0].ShadowReach, all[0].PlantReach, all[0].Grass));
    }

    [Theory]
    [InlineData(29.4, Quality.High, Quality.Medium)]
    [InlineData(12, Quality.Medium, Quality.Low)]
    [InlineData(12, Quality.Low, null)]
    [InlineData(29.6, Quality.High, null)]
    [InlineData(80, Quality.Medium, null)]
    public void A_slow_result_offers_the_next_lower_quality(double fps, Quality quality, Quality? offer) =>
        Assert.Equal(offer, FrameLog.LowerFor(fps, quality));

    [Fact]
    public void Each_choice_has_its_words()
    {
        foreach (var language in Texts.Languages.Select(Texts.Load))
        {
            Assert.All(Enum.GetValues<Quality>(), quality => Assert.True(language.Has($"quality.{quality}") && language.Has($"quality.{quality}.help")));
            Assert.All(PictureChoice.Limits, limit => Assert.True(language.Has($"limit.{limit}")));
        }
    }
}
