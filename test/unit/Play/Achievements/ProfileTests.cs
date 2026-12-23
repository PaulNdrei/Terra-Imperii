using System.Text;
using Terra.Play.Achievements;
using Terra.Sim.Achievements;
using Xunit;

namespace Terra.Play.Tests.Achievements;

public sealed class ProfileTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), $"terra-{Path.GetRandomFileName()}");

    private string PathOf(string name = ProfileFile.Name) => Path.Combine(_folder, name);

    private ProfileFile File => new(PathOf());

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, true);
        }
    }

    private static Profile Of(long at, string city, params Achievement[] achievements) => Profile.Of(achievements, at, city);

    private static Profile Text(string json) => Profile.Read(Encoding.UTF8.GetBytes(json));

    [Fact]
    public void Two_profiles_join_and_keep_the_first_time_of_each_achievement()
    {
        var mine = Of(20, "Alba", Achievement.FirstCamp, Achievement.Town);
        var other = Of(10, "Pia", Achievement.FirstCamp, Achievement.City);
        foreach (var both in (Profile[])[mine.With(other), other.With(mine)])
        {
            Assert.Equal(3, both.Count);
            Assert.Equal((10, "Pia"), (both.Of(Achievement.FirstCamp)!.At, both.Of(Achievement.FirstCamp)!.City));
            Assert.Equal("Alba", both.Of(Achievement.Town)!.City);
        }
        Assert.Null(mine.Of(Achievement.City));
    }

    [Fact]
    public void A_branch_can_be_complete_with_many_cities()
    {
        var crafts = AchievementKinds.Of(Branch.Crafts).Select(kind => kind.Achievement).ToArray();
        var part = Of(1, "Alba", crafts[1..]);
        Assert.False(part.Has(Branch.Crafts));
        Assert.True(part.With(Of(2, "Pia", crafts[0])).Has(Branch.Crafts));
    }

    // A later version can add an achievement to a branch.
    [Fact]
    public void A_win_of_a_city_stays_and_is_no_achievement_of_its_own()
    {
        var won = Profile.Read(Profile.Of([Achievement.Town], 1, "Alba", Branch.Families).Write()).With(Profile.Empty);
        Assert.Equal((1, true, false), (won.Count, won.Has(Branch.Families), won.Has(Branch.Crafts)));
    }

    // After an update that fails, the launcher opens the older game.
    [Fact]
    public void An_older_game_keeps_what_a_newer_one_wrote()
    {
        var newer = Text("""{"format":7,"title":"Consul","achievements":[{"name":"FirstTrade","at":5,"city":"Alba","ship":"Argo"}]}""");
        var again = Encoding.UTF8.GetString(newer.With(Of(9, "Pia", Achievement.Town)).With(Profile.Empty).Write());
        foreach (var part in (string[])["\"format\": 7", "Consul", "FirstTrade", "Argo", "Town"])
        {
            Assert.Contains(part, again, StringComparison.Ordinal);
        }
    }

    [Theory]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("[]")]
    [InlineData("{}")]
    [InlineData("""{"format":1,"achievements":[null]}""")]
    [InlineData("""{"format":1,"achievements":[{"at":5,"city":"Alba"}]}""")]
    [InlineData("""{"format":1,"achievements":[{"name":"Town","at":999999999999999,"city":"Alba"}]}""")]
    [InlineData("""{"format":1,"achievements":[{"name":"Town","at":5,"ci""")]
    public void A_file_that_is_no_profile_is_damage(string json) => Assert.Throws<InvalidDataException>(() => Text(json));

    [Fact]
    public void A_damaged_profile_goes_aside_and_a_new_one_begins()
    {
        Directory.CreateDirectory(_folder);
        for (var i = 1; i <= 2; i++)
        {
            System.IO.File.WriteAllText(PathOf(), $"broken {i}");
            Assert.Equal(0, File.Look().Count);
            Assert.Equal(1, File.Add(Of(5, "Alba", Achievement.Town)).Count);
            Assert.Equal(1, File.Look().Count);
            Assert.Equal($"broken {i}", System.IO.File.ReadAllText(PathOf($"{ProfileFile.Name}.damaged-{i}")));
        }
    }

    [Fact]
    public async Task Two_games_at_the_same_time_lose_nothing()
    {
        var all = Enum.GetValues<Achievement>();
        await Task.WhenAll(all.Select(achievement => Task.Run(() => File.Add(Of(5, "Alba", achievement)), TestContext.Current.CancellationToken)));
        Assert.Equal(all.Length, File.Look().Count);
    }

    [Fact]
    public void An_export_also_has_what_another_copy_of_the_game_wrote()
    {
        var mine = new ProfileKeeper(File);
        new ProfileKeeper(File).Import(Copy(Of(5, "Alba", Achievement.Town).Write()));
        mine.Export(PathOf("mine.json"));
        Assert.Equal(1, Profile.Read(System.IO.File.ReadAllBytes(PathOf("mine.json"))).Count);
    }

    [Fact]
    public void Two_good_files_that_are_too_much_together_change_nothing()
    {
        static byte[] Many(string name) => Encoding.UTF8.GetBytes(
            $$"""{"format":1,"achievements":[{{string.Join(',', Enumerable.Range(0, 600).Select(i => $$"""{"name":"{{name}}{{i}}","at":5,"city":"Alba"}"""))}}]}""");
        Assert.Equal(600, File.Import(Copy(Many("A"))).Count);
        Assert.Throws<InvalidDataException>(() => File.Import(Copy(Many("B"))));
        Assert.Equal(600, File.Look().Count);
    }

    private string Copy(byte[] bytes)
    {
        Directory.CreateDirectory(_folder);
        System.IO.File.WriteAllBytes(PathOf("copy.json"), bytes);
        return PathOf("copy.json");
    }

    [Fact]
    public void An_exported_profile_joins_the_one_of_another_computer()
    {
        var mine = new ProfileKeeper(File);
        mine.Give(Of(5, "Alba", Achievement.Town));
        mine.Export(PathOf("copy.json"));

        var other = new ProfileFile(PathOf("other/profile.json"));
        var theirs = new ProfileKeeper(other);
        theirs.Give(Of(9, "Pia", Achievement.City));
        theirs.Import(PathOf("copy.json"));
        Assert.Equal(2, theirs.Now.Count);
        Assert.Equal(2, other.Look().Count);

        System.IO.File.WriteAllText(PathOf("copy.json"), "no profile");
        Assert.Throws<InvalidDataException>(() => theirs.Import(PathOf("copy.json")));
        Assert.Equal(2, other.Look().Count);
    }

    // A file in the place of the folder: each write fails, as on a full disk.
    [Fact]
    public void What_the_disk_refuses_waits_for_the_next_time()
    {
        System.IO.File.WriteAllText(_folder, "");
        var keeper = new ProfileKeeper(File);
        keeper.Give(Of(5, "Alba", Achievement.Town));
        keeper.Wait();
        Assert.NotNull(keeper.Problem);
        Assert.Equal(1, keeper.Now.Count);
        System.IO.File.Delete(_folder);
        keeper.Finish();
        Assert.Null(keeper.Problem);
        Assert.Equal(1, File.Look().Count);
    }

    [Fact]
    public void A_game_for_a_picture_has_a_profile_with_no_file()
    {
        var keeper = new ProfileKeeper(null);
        keeper.Give(Of(5, "Alba", Achievement.Town));
        keeper.Wait();
        Assert.Equal((1, false), (keeper.Now.Count, keeper.CanKeep));
        Assert.False(Directory.Exists(_folder));
    }

    [Fact]
    public void Each_city_has_a_name_that_never_changes()
    {
        Assert.Equal("Aurelia Valentia", CityNames.Of(3 + (19 * 20)));
        Assert.Equal(CityNames.Of(long.MinValue), CityNames.Of(long.MinValue));
        Assert.Equal(400, Enumerable.Range(0, 400).Select(city => CityNames.Of(city)).Distinct().Count());
    }
}
