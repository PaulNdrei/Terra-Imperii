using Terra.Rivals;
using Terra.Sim.Families;
using Xunit;

namespace Terra.Sim.Tests.Rivals;

public sealed class LeagueTests
{
    private static Story City(string mayor, int place, int people, int hungry = 0) => new()
    {
        Mayor = mayor,
        Land = 1,
        Place = place,
        Log = new(0, 0, 0, 0, hungry, 0, 0),
        Days = [new(1, people, 0, 0, 0, 0, 0, 0, [])],
    };

    private static Game Play(ulong land, Story first, Story second) => new(land, [first, second], []);

    [Fact]
    public void A_better_place_does_not_make_a_better_mayor()
    {
        // Place 2 always gives 20 people more.
        Game[] games = [Play(1, City("new", 0, 40), City("old", 1, 60)), Play(1, City("old", 0, 40), City("new", 1, 60))];
        Assert.Equal(new Score(0, 0, 1), Score.Of(games, "new"));
        games = [Play(1, City("new", 0, 45), City("old", 1, 60)), Play(1, City("old", 0, 40), City("new", 1, 65))];
        Assert.Equal(new Score(1, 0, 0), Score.Of(games, "new"));
        Assert.Equal(new Score(0, 1, 0), Score.Of(games, "old"));
    }

    [Fact]
    public void A_larger_city_with_hungry_deaths_is_no_better_one()
    {
        Assert.True(City("a", 0, 50, hungry: 5).Points < City("a", 0, 40).Points);
        Assert.Equal(0, City("a", 0, 0).Points);
        // A rival is a small town. A higher limit alone is no better mayor.
        Assert.Equal(City("a", 0, 70).Points, City("a", 0, 200).Points);
    }

    [Fact]
    public void Few_wins_can_be_luck()
    {
        Assert.Equal(1, new Score(0, 0, 9).Chance);
        Assert.Equal(1 / 32.0, new Score(5, 0, 3).Chance, 6);
        Assert.Equal(6 / 16.0 + (5 / 16.0), new Score(2, 2, 0).Chance, 6);
        Assert.InRange(new Score(700, 400, 0).Chance, 0, 1e-15);
        Assert.False(new Score(30, 20, 0).IsBetter);
        Assert.True(new Score(33, 17, 0).IsBetter);
    }

    [Fact]
    public void The_strength_grows_with_the_wins_and_with_the_strength_of_the_others()
    {
        Assert.Equal(1_000, League.Strength([(1_000, new(20, 20, 10))]));
        Assert.InRange(League.Strength([(1_000, new(64, 36, 0))]), 1_095, 1_105);
        Assert.InRange(League.Strength([(1_000, new(0, 0, 50)), (1_200, new(0, 0, 50))]), 1_099, 1_101);
        Assert.InRange(League.Strength([(1_000, new(50, 0, 0))]), 1_500, 2_000);
    }

    [Fact]
    public void The_league_reads_what_it_wrote()
    {
        var file = Path.GetTempFileName();
        Rank[] ranks = [new("mayor-1", 1_000, 0), new("mayor-2", 1_100, 100)];
        League.Write(file, ranks);
        Assert.Equal(ranks, League.Read(file));
        // The check of the text format wants this on Windows too.
        Assert.DoesNotContain("\r", File.ReadAllText(file), StringComparison.Ordinal);
        File.Delete(file);
    }
}
