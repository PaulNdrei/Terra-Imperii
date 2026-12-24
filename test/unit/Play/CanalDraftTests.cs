using Terra.Play.Build;
using Terra.Play.Selections;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Farming;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using Terra.Sim.Tests;
using Terra.Sim.Water;
using Xunit;

namespace Terra.Play.Tests;

public sealed class CanalDraftTests
{
    private static readonly Texts English = Texts.Load("en");

    // The river is at the west edge, and it rains little.
    private readonly SmallTown _town = new(80, (c, _) => c < 4 ? Ground.River : Ground.Grass, (c, _) => 5_000 + Math.Clamp((c - 60) * 500, 0, 3_000), climate: new(20, 10, 20, 20, 0, 1));

    [Fact]
    public void A_drag_from_the_middle_of_the_river_to_a_field_ends_beside_the_field()
    {
        var farm = _town.Farm(40, 20, 30);
        var field = _town.World.Get<Field>(farm).Cells;
        var canal = Draft.Canal(_town.World, new(1, 24), field[12]);
        Assert.True(canal.Fits && canal.IsLine);
        Assert.Equal(new PlaceCanal(canal.Cells), canal.Order);
        Assert.Equal(canal.Cells.Count, canal.Copies);
        Assert.Contains(field, cell => Math.Abs(cell.C - canal.Cells[^1].C) + Math.Abs(cell.R - canal.Cells[^1].R) == 1);
        Assert.DoesNotContain(canal.Cells, field.Contains);
    }

    [Fact]
    public void A_canal_that_cannot_be_says_why_on_the_straight_line()
    {
        Assert.Equal(Refusal.CanalNeedsWater, Draft.At(_town.World, BuildingType.Canal, SmallTown.At(30, 30), 0).Reason);
        Assert.Equal((Refusal.None, 1), (Draft.At(_town.World, BuildingType.Canal, SmallTown.At(2, 30), 0).Reason, Draft.At(_town.World, BuildingType.Canal, SmallTown.At(2, 30), 0).Cells.Count));
        var hill = Draft.Canal(_town.World, new(4, 30), new(70, 30));
        Assert.Equal((Refusal.WaterCannotClimb, 67), (hill.Reason, hill.Cells.Count));
    }

    [Fact]
    public void A_waiting_canal_keeps_its_ground_but_a_road_can_cross_it()
    {
        _town.Order(Draft.Canal(_town.World, new(4, 30), new(30, 30)).Order);
        var waiting = Waiting.Drafts(_town.World);
        Assert.Equal(27, Assert.Single(waiting).Cells.Count);
        Assert.Equal((true, 0), (Draft.Road(_town.World, new(10, 26), new(10, 34)).Among(waiting) is var road && road.Fits, road.Bad.Count));
        Assert.Equal(Refusal.SomethingInTheWay, Draft.At(_town.World, BuildingType.Hut, SmallTown.At(15, 30), 0).Among(waiting).Reason);
        Assert.Equal(Refusal.SomethingInTheWay, Draft.Canal(_town.World, new(4, 30), new(20, 30)).Among(waiting).Reason);

        // The next canal can go on from the waiting one.
        var next = Draft.Canal(_town.World, new(30, 30), new(40, 30), waiting).Among(waiting);
        Assert.Equal((true, new Cell(31, 30), 10), (next.Fits, next.Cells[0], next.Cells.Count));
        Assert.Equal(Refusal.CanalNeedsWater, Draft.Canal(_town.World, new(30, 30), new(40, 30)).Reason);
        Waiting.Drafts(_town.World, [new PlaceBuilding(BuildingType.Hut, 20, 40, 0)]).ToList()
            .ForEach(hut => Assert.Equal(Refusal.BlocksAnEntrance, Draft.Canal(_town.World, new(4, 43), new(21, 43)).Among([hut]).Reason));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_click_on_a_bridge_takes_the_road_and_a_second_click_the_canal(bool isRoadFirst)
    {
        int Road() => _town.Building(BuildingType.Road, 12, 30).Id;
        int Canal() => _town.Building(BuildingType.Canal, 12, 30).Id;
        var (road, canal) = isRoadFirst ? (Road(), Canal()) : (Canal(), Road()) is var (first, second) ? (second, first) : default;
        var plot = FlatPlace.All(_town.World)[new(12, 30)];
        Assert.Equal(new FlatPlace(road, canal), plot);
        var selection = new Selection();
        int[] Click()
        {
            selection.Click(plot.Top, false, plot.Below);
            return [.. selection.Items];
        }
        Assert.Equal([road], Click());
        Assert.Equal([canal], Click());
        Assert.Equal([road], Click());
    }

    [Fact]
    public void The_panel_says_where_the_water_comes_from()
    {
        string Of(SmallTown town, int c, int r) => WaterWords.OfField(town.World, English, [new(c, r), new(c + 1, r)]);
        Assert.Equal("This field gets enough water from rain", Of(new SmallTown(), 30, 30));
        Assert.Equal("This field gets enough water from the river", Of(_town, 10, 30));
        Assert.StartsWith("This field is dry", Of(_town, 58, 30));
        Assert.StartsWith("This field is a little dry", Of(_town, 32, 30));
        Canals.Found(_town.World, Draft.Canal(_town.World, new(4, 40), new(58, 40)).Cells, true, 0);
        _town.Run(1);
        Assert.Equal("This field gets enough water from the canal", Of(_town, 57, 35));
        var canal = _town.World.All<Channel>()[^1].Entity;
        Assert.StartsWith("The river flows here", BuildingWords.State(_town.World, English, canal.Id));
        _town.World.Destroy(_town.World.All<Channel>()[3].Entity);
        _town.Run(1);
        Assert.StartsWith("No water comes here", BuildingWords.State(_town.World, English, canal.Id));
        Assert.Equal("It costs only work", BuildingWords.Costs(English, BuildingKinds.Of(BuildingType.Canal, Civilization.Rome).Cost));
        Assert.DoesNotContain(Command.Replace, Commands.Shared(_town.World, [canal.Id]));
    }

    [Fact]
    public void The_notice_of_a_dry_field_shows_the_canal_as_the_help()
    {
        _town.Farm(50, 20, 30);
        _town.Person(45, 30);
        _town.World.Set(_town.World.All<Sim.Citizens.Citizen>()[0].Entity, Sim.Living.Needs.Fresh);
        _town.Run(100);
        var notice = CityWords.Notices(_town.World, English).Single(notice => notice.Build == BuildingType.Canal);
        Assert.Equal("A field is too dry, so the plants grow very slowly. Dig a canal from the river to it", notice.Text);
    }
}
