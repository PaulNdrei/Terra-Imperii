using Terra.Play.Achievements;
using Terra.Play.Words;
using Terra.Sim.Achievements;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Xunit;

namespace Terra.Play.Tests.Achievements;

public sealed class RewardTests
{
    private static readonly Texts English = Texts.Load("en");
    private readonly World _world = new(1, []);

    private void Earn(params Achievement[] achievements)
    {
        foreach (var achievement in achievements)
        {
            _world.Set(_world.Create(), new Earned(achievement, _world.Now));
        }
    }

    [Fact]
    public void News_comes_once_and_all_of_one_look_together()
    {
        Earn(Achievement.FirstCamp);
        var rewards = new Rewards(_world, "");
        Assert.Empty(rewards.Look(_world));
        Earn(Achievement.OwnBread, Achievement.FreshWater);
        Assert.Equal([Achievement.FreshWater, Achievement.OwnBread], rewards.Look(_world));
        Assert.Empty(rewards.Look(_world));
    }

    [Fact]
    public void A_win_waits_until_the_player_saw_it_also_after_a_load()
    {
        _world.Set(_world.Create(), new Won(Branch.Crafts, 5));
        var rewards = new Rewards(_world, "Trade");
        _world.Set(_world.Create(), new Won(Branch.Welfare, 5));
        Assert.Equal([Branch.Welfare, Branch.Crafts], rewards.NewWins(_world));
        rewards.Saw([Branch.Crafts]);
        Assert.Equal([Branch.Welfare], rewards.NewWins(_world));
        Assert.Equal("Crafts,Trade", rewards.Wins);
        Assert.Equal([Branch.Welfare], new Rewards(_world, rewards.Wins).NewWins(_world));
    }

    [Fact]
    public void An_old_city_can_win_with_two_branches_at_once()
    {
        Assert.StartsWith("Alba completed the branch Crafts.", AchievementWords.Win(English, "Alba", [Branch.Crafts]), StringComparison.Ordinal);
        Assert.StartsWith("Alba completed the branches Welfare and Crafts.", AchievementWords.Win(English, "Alba", [Branch.Welfare, Branch.Crafts]), StringComparison.Ordinal);
    }

    [Fact]
    public void The_page_says_what_is_missing_and_how_much()
    {
        for (var i = 0; i < 38; i++)
        {
            _world.Set(_world.Create(), new Citizen(Sex.Female, 0, 50, 50, 50));
        }
        Earn(Achievement.Village);
        var lines = AchievementWords.City(_world, English, Branch.Families);
        Assert.Equal(("38 of 50 people", 0.76f, false), lines.Where(line => line.Name == "A town").Select(line => (line.State, line.Share, line.IsDone)).Single());
        Assert.Empty(lines.Single(line => line.Name == "The first child").State);
        Assert.Equal(("Spring, year 1", 1f, true), lines.Where(line => line.Name == "A real village").Select(line => (line.State, line.Share, line.IsDone)).Single());
    }

    [Fact]
    public void The_page_of_all_games_says_when_and_where()
    {
        var lines = AchievementWords.All(Profile.Of([Achievement.Town], 1_800_000_000, "Aurelia Alba"), English, Branch.Families);
        Assert.EndsWith("/01/2027, in Aurelia Alba", lines.Single(line => line.IsDone).State, StringComparison.Ordinal);
        Assert.All(lines.Where(line => !line.IsDone), line => Assert.Empty(line.State));
    }

    [Fact]
    public void One_message_can_have_one_or_many_achievements()
    {
        Assert.Equal(("A town", "Fifty people live here now."), AchievementWords.Message(English, [Achievement.Town]));
        Assert.Equal(("2 achievements", "The first axes · A town"), AchievementWords.Message(English, [Achievement.FirstCamp, Achievement.Town]));
    }

    [Fact]
    public void Each_achievement_and_branch_has_all_its_words()
    {
        var keys = Enum.GetValues<Achievement>().SelectMany(item => (string[])[$"achievement.{item}", $"achievement.{item}.help", $"achievement.{item}.done"])
            .Concat(AchievementKinds.All.Where(kind => kind.Look(_world).Needs > 1).Select(kind => $"achievement.{kind.Achievement}.progress"))
            .Concat(Enum.GetValues<Branch>().Select(branch => $"branch.{branch}"));
        Assert.Equal([], keys.Where(key => !English.Has(key)));
    }
}
