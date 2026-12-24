using Terra.Play.Maps;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Deposits;
using Terra.Sim.Goods;
using Terra.Sim.Notices;
using Terra.Sim.Terrain;
using Terra.Sim.Tests;
using Terra.Sim.Work;
using Xunit;
using RuleNotice = Terra.Sim.Notices.Notice;

namespace Terra.Play.Tests;

public sealed class DigWordTests
{
    private static readonly Texts English = Texts.Load("en");
    private static readonly Building Poor = new(BuildingType.Quarry, 6, 28, 0);

    // The poor zone is in the west and the rich one in the northeast.
    private static (SmallTown Town, Entity West) Land(int left, int other = 1_000)
    {
        var town = new SmallTown(ground: (c, _) => c is < 16 or >= 48 ? Ground.Stone : Ground.Grass, zones: (c, _) => c < 16 ? (1, 10) : c >= 48 ? (2, 100) : (0, 0));
        var west = town.Deposit(1, 1_000);
        town.World.Set(west, new Deposit(1, Good.Stone, left, 1_000, SmallTown.At(8, 40)));
        town.World.Set(town.Deposit(2, 1_000), new Deposit(2, Good.Stone, other, 1_000, SmallTown.At(56, 10)));
        return (town, west);
    }

    [Fact]
    public void A_plan_says_how_rich_the_ground_is_and_what_is_left()
    {
        var world = Land(300).Town.World;
        Assert.Equal("Poor ground: 60% of the usual speed", DigWords.Ground(world, English, Poor));
        Assert.Equal("Rich ground: 150% of the usual speed", DigWords.Ground(world, English, Poor with { Column = 52 }));
        Assert.Equal("The ground still has 300 stones", DigWords.Left(world, English, Poor));
        Assert.Null(DigWords.Ground(world, English, new(BuildingType.Hut, 30, 30, 0)));
        Assert.Null(DigWords.Left(world, English, new(BuildingType.Hut, 30, 30, 0)));
    }

    [Fact]
    public void After_some_work_the_panel_says_for_how_many_years_the_ground_is_enough()
    {
        var (town, west) = Land(1_000);
        var quarry = town.Building(BuildingType.Quarry, 6, 28, 0, (Good.Tool, 5));
        town.World.Set(town.Person(10, 34), new Job(quarry.Id, true));
        town.Run(Calendar.TicksPerDay + 200);
        var dug = 1_000 - town.World.Get<Deposit>(west).Left;
        Assert.True(dug > 0, $"{dug}");
        var words = DigWords.Left(town.World, English, Poor)!;
        var years = int.Parse(words[(words.IndexOf("about ", StringComparison.Ordinal) + 6)..words.LastIndexOf(' ')], System.Globalization.CultureInfo.InvariantCulture);

        // The same count from the whole time. The history looks a few times in a day, so it is not exact.
        var expected = (1_000.0 - dug) * town.World.Now / dug / Calendar.TicksPerYear;
        Assert.InRange(years, (expected * 0.6) - 1, (expected * 1.5) + 1);
    }

    [Fact]
    public void An_empty_quarry_says_what_to_do()
    {
        var (town, _) = Land(0);
        var quarry = town.Building(BuildingType.Quarry, 6, 28);
        Assert.Equal("The ground is empty", DigWords.Left(town.World, English, Poor));
        Assert.StartsWith("The ground is empty. Take the quarry down", BuildingWords.State(town.World, English, quarry.Id), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(NoticeKind.LittleLeftToDig, 120, 1_000, "The ground under the quarry comes to its end: it has 120 stones. The next zone is 110 m to the northeast. Open a quarry there")]
    [InlineData(NoticeKind.LittleLeftToDig, 120, 0, "The ground under the quarry comes to its end: it has 120 stones. No other zone has much left. A neighbor can bring you some")]
    [InlineData(NoticeKind.NothingLeftToDig, 1, 1_000, "The ground of the quarry is empty. The next zone is 110 m to the northeast. Open a quarry there")]
    public void The_notice_names_the_next_zone(NoticeKind kind, int count, int other, string text)
    {
        var (town, _) = Land(120, other);
        var quarry = town.Building(BuildingType.Quarry, 6, 28);
        town.World.Set(town.World.Create(), new RuleNotice(kind, Severity.Info, SmallTown.At(6, 28), quarry.Id, count, 0, 0));
        Assert.Equal(text, CityWords.AllNotices(town.World, English).Single(notice => notice.Key == $"notice.{kind}").Text);
    }

    [Theory]
    [InlineData(0, -9, "North")]
    [InlineData(9, -9, "NorthEast")]
    [InlineData(9, 1, "East")]
    [InlineData(-5, 9, "SouthWest")]
    [InlineData(-9, 3, "West")]
    public void A_direction_has_one_of_eight_words(int east, int south, string way) =>
        Assert.Equal(way, DigWords.Way(new(0, 0), new(east * 1_000, south * 1_000)));

    [Fact]
    public void The_picture_of_the_ground_opens_the_rich_part_first()
    {
        var town = new SmallTown(ground: (_, _) => Ground.Stone, zones: (c, _) => (1, c < 32 ? 20 : 90));
        var zone = town.Deposit(1, 1_000);
        var picture = new DugPicture(town.World);
        (int Used, int Rich) At(int c) => (picture.Pixels[c * 2], picture.Pixels[(c * 2) + 1]);
        Assert.Equal(((0, 51), (0, 229)), (At(5), At(50)));
        Assert.False(picture.Refresh(town.World));

        town.World.Set(zone, town.World.Get<Deposit>(zone) with { Left = 700 });
        Assert.True(picture.Refresh(town.World));
        Assert.Equal(30, picture.Used(1));
        Assert.True(At(50).Used > 100 && At(5).Used == 0, $"{At(5)} {At(50)}");

        town.World.Set(zone, town.World.Get<Deposit>(zone) with { Left = 0 });
        picture.Refresh(town.World);
        Assert.Equal((255, 255), (At(5).Used, At(50).Used));
    }
}
