using Terra.Play.Setup;
using Terra.Play.Words;
using Terra.Sim.Civilizations;
using Terra.Sim.Deposits;
using Terra.Sim.Sight;
using Terra.Sim.Terrain;
using Xunit;

namespace Terra.Play.Tests.Setup;

public sealed class GameSetupTests
{
    private const Civilization Rome = Civilization.Rome;
    private const Civilization Egypt = Civilization.Egypt;

    private static GameSetup New(params Civilization[] offered) => new(offered, _ => "");

    [Fact]
    public void A_player_who_chooses_nothing_gets_a_new_land_with_a_neighbor()
    {
        Assert.Equal(GameChoices.Land(12) with { Neighbor = Rome }, New(Rome).Choose(12, 0));
        Assert.Equal(GameChoices.Land(12) with { Neighbor = Egypt }, New(Rome, Egypt).Choose(12, 0));
    }

    [Fact]
    public void Each_choice_reaches_the_game()
    {
        var setup = New(Rome, Egypt);
        (setup[GameSetup.Place], setup[GameSetup.People], setup[GameSetup.Neighbor]) = ("latium", "Egypt", "none");

        // The number is only for a new land.
        Assert.Equal(GameChoices.At("latium") with { People = Egypt }, setup.Choose(12, 3));
        setup[GameSetup.Neighbor] = "Egypt";
        Assert.Equal(Egypt, setup.Choose(12, 3).Neighbor);
        Assert.Equal(Materials.Plenty, setup.Choose(12, 3).Materials);
        setup[GameSetup.Amount] = "scarce";
        Assert.Equal(Materials.Scarce, setup.Choose(12, 3).Materials);
        Assert.Throws<ArgumentException>(() => setup[GameSetup.People] = "Atlantis");
    }

    [Theory]
    [InlineData("known", "all", true, false)]
    [InlineData("known", "fog", true, true)]
    [InlineData("explore", "all", false, false)]
    [InlineData("explore", "fog", false, true)]
    public void The_map_and_the_view_reach_the_game_together(string map, string sight, bool isMapKnown, bool hasFog)
    {
        var setup = New(Rome);
        (setup[GameSetup.Map], setup[GameSetup.Sight]) = (map, sight);
        Assert.Equal(new Vision(isMapKnown, hasFog), setup.Choose(12, 0).Vision);
    }

    [Fact]
    public void Only_a_real_choice_stays_in_the_memory()
    {
        var setup = New(Rome);
        setup[GameSetup.Sight] = "fog";
        Assert.Equal(["fog"], setup.Choices.Select(setup.MemoryOf).Where(memory => memory.Length > 0));
    }

    [Fact]
    public void The_surprise_comes_from_the_number_of_a_new_land_and_from_the_luck_on_a_real_place()
    {
        var setup = New(Rome, Egypt);
        setup[GameSetup.People] = "surprise";
        Assert.Equal((Rome, Egypt), (setup.Choose(2, 1).People, setup.Choose(3, 0).People));
        Assert.All(Enumerable.Range(0, 4), number => Assert.NotEqual(setup.Choose((ulong)number, 0).People, setup.Choose((ulong)number, 0).Neighbor));
        setup[GameSetup.Place] = "athens";
        Assert.Equal((Rome, Egypt), (setup.Choose(3, 0).People, setup.Choose(2, 1).People));
    }

    [Fact]
    public void With_one_civilization_nothing_is_left_to_the_surprise() =>
        Assert.Equal(["Rome", "Rome", "none"], New(Rome).Choices.Where(choice => choice.Part == SetupPart.City).SelectMany(choice => choice.Options));

    [Fact]
    public void It_begins_with_the_last_game_and_a_strange_memory_gives_the_first_option()
    {
        var last = new Dictionary<string, string> { [GameSetup.Place] = "naples", [GameSetup.People] = "Atlantis", [GameSetup.Neighbor] = "none", [GameSetup.Amount] = "endless" };
        Assert.Equal(GameChoices.At("naples") with { Materials = Materials.Endless }, new GameSetup([Rome], key => last.GetValueOrDefault(key, "")).Choose(1, 1));
    }

    [Fact]
    public void An_arrow_goes_around_all_options()
    {
        var setup = New(Rome, Egypt);
        var choice = setup.Choices.Single(choice => choice.Key == GameSetup.Neighbor);
        setup.Turn(choice, -1);
        Assert.Equal("none", setup[choice.Key]);
        setup.Turn(choice, 1);
        setup.Turn(choice, 1);
        Assert.Equal("Rome", setup[choice.Key]);
    }

    [Fact]
    public void Each_option_has_a_name_and_a_sentence_in_each_language()
    {
        var setup = New(Rome, Egypt);
        foreach (var texts in Texts.Languages.Select(Texts.Load))
        {
            foreach (var choice in setup.Choices)
            {
                Assert.True(texts.Has($"setup.{choice.Key}"), choice.Key);
                foreach (var option in choice.Options)
                {
                    setup[choice.Key] = option;
                    Assert.All((string[])[setup.NameOf(choice, texts), setup.HelpOf(choice, texts)], text => Assert.False(texts.Has(text) || text.Contains("setup.", StringComparison.Ordinal) || text.StartsWith($"{choice.Words}.", StringComparison.Ordinal), text));
                }
            }
        }
    }

    [Fact]
    public void The_preview_shows_where_both_cities_really_start()
    {
        var choices = GameChoices.Land(12) with { Neighbor = Egypt };
        var world = NewGame.Create(choices, []);
        var preview = LandPreview.Of(choices with { Neighbor = null }, 40);
        Assert.Equal((40, 40 * 40 * 3), (preview.Side, preview.Pixels.Count));
        var land = world.All<Land>()[0].Component;
        Assert.Equal(land.Columns, LandPreview.Of(choices, 5_000).Side);
        var (mine, other) = (land.Start, world.All<Terra.Sim.Cities.City>().Single().Component.Middle);
        Assert.Equal(mine.X, preview.Mine.East * land.Columns * Land.CellSize, 1.0);
        Assert.Equal(other.Z, preview.Neighbor!.Value.South * land.Rows * Land.CellSize, 1.0);

        // The hand that chooses the land sees each zone, on the ground that has the stone.
        Assert.Equal(world.All<Deposit>().Count, preview.Zones.Count);
        Assert.All(preview.Zones, zone => Assert.NotEqual(0, land.ZoneAt((int)(zone.Spot.East * land.Columns * Land.CellSize), (int)(zone.Spot.South * land.Rows * Land.CellSize))));
    }
}
