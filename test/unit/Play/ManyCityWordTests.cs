using Terra.Play.Cities;
using Terra.Play.Diplomacy;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.Terrain;
using Terra.Sim.Tests;
using Terra.Sim.Tests.Cities;
using Terra.Sim.Tests.Living;
using Xunit;

namespace Terra.Play.Tests;

/// <summary>What the screen says when the land has several neighbors.</summary>
public sealed class ManyCityWordTests
{
    private static readonly Texts English = Texts.Load("en");

    // Ours, Veii and Caere.
    private static (SmallTown Town, int Veii, int Caere) Three()
    {
        var (town, veii, _, _) = Neighbors.Two([(Good.Bread, 60)], [(Good.Bread, 60)]);
        var caere = town.City(55, 15, "Caere");
        town.Building(BuildingType.Store, 53, 10, 0, (Good.Bread, 60)).For(town, caere);
        town.Settler(53, 18).For(town, caere);
        return (town, veii, caere);
    }

    [Fact]
    public void Each_neighbor_has_its_own_page_and_says_how_it_is_with_the_others()
    {
        var (town, veii, caere) = Three();
        Assert.Equal([veii, caere], NeighborNews.Known(town.World));
        Assert.Equal("Caere: not met yet", Assert.Single(RelationWords.Ties(town.World, English, veii)).Text);
        string Tie(Relation relation)
        {
            Relations.Change(town.World, veii, caere, _ => relation);
            return Assert.Single(RelationWords.Ties(town.World, English, veii)).Text;
        }
        Relation Met(int trust, Stance stance = Stance.Open) => new(veii, caere, new([new(RelationPart.Trust, RelationCause.Visits, trust * 10)]), stance, LastMessage: 1);
        Assert.Equal("Caere: calm", Tie(Met(0)));
        Assert.Equal("Caere: friends", Tie(Met(40)));
        Assert.Equal("Caere: no trust", Tie(Met(-40)));
        Assert.Equal("Caere: the doors are closed", Tie(Met(40, Stance.Closed)));
        town.World.Set(town.World.Create(), new Agreement(caere, veii, new(Good.Bread, 5), new(Good.Wood, 2), 1, true, 0, 0, 0));
        Assert.Equal("Caere: they trade", Tie(Met(0)));

        // A messenger of one city is no messenger of the other one.
        var guest = town.Settler(20, 60).For(town, caere);
        town.World.Set(guest, new Journey(Ownership.FirstCity, Purpose.Greet, 0, Stage.Wait, 0, Load.None, Load.None));
        Assert.Equal((guest.Id, null, guest.Id), (MessengerWords.Waiting(town.World, caere), MessengerWords.Waiting(town.World, veii), MessengerWords.Waiting(town.World)));
        Assert.StartsWith("A messenger from Caere", RelationWords.Summary(town.World, English, caere), StringComparison.Ordinal);
        Assert.DoesNotContain("messenger", RelationWords.Summary(town.World, English, veii), StringComparison.Ordinal);
    }

    [Fact]
    public void The_news_name_the_neighbor_and_a_click_opens_its_page()
    {
        var (town, veii, caere) = Three();
        Outcomes.Close(town.World, caere, Ownership.FirstCity);
        var notice = CityWords.AllNotices(town.World, English).Single(notice => notice.Key == "notice.DoorsClosed");
        Assert.StartsWith("Caere closed its doors to us", notice.Text, StringComparison.Ordinal);
        Assert.Equal(caere, notice.Target);
        Outcomes.Close(town.World, veii, Ownership.FirstCity);
        town.Run(100);
        Assert.StartsWith("No new family comes, because the doors of Veii and Caere are closed to us",
            CityWords.AllNotices(town.World, English).Single(notice => notice.Key == "notice.NoFamilies").Text, StringComparison.Ordinal);
    }

    [Fact]
    public void Each_neighbor_has_a_flag_with_its_own_color_and_form()
    {
        var (town, veii, caere) = Three();
        Assert.Equal((CityFlag.Of(0), CityFlag.Of(1)), (CityFlag.Of(town.World, veii), CityFlag.Of(town.World, caere)));
        var flags = Enumerable.Range(0, CityFlag.Count).Select(CityFlag.Of).ToArray();
        Assert.Equal(GameChoices.MostNeighbors, flags.Length);
        double[] heights = [0.1, 0.25, 0.4, 0.55, 0.9];
        Assert.Equal(flags.Length, flags.Select(flag => flag.Cloth).Distinct().Count());
        Assert.Equal(flags.Length, flags.Select(flag => string.Join(' ', heights.Select(row => $"{flag.Length(row):0.00}"))).Distinct().Count());
        Assert.Equal(flags.Length, flags.Select(flag => string.Join(' ', heights.SelectMany(row => (bool[])[flag.IsLight(row, 0.1), flag.IsLight(row, 0.5)]))).Distinct().Count());
        Assert.All(flags, flag => Assert.All(heights, row => Assert.InRange(flag.Length(row), 0.1, 1.1)));
    }
}
