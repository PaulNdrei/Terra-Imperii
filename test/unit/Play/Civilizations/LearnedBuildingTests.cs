using Terra.Play.Build;
using Terra.Play.Keys;
using Terra.Play.Knowledge;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Knowledge;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using Terra.Sim.Tests;
using Xunit;

namespace Terra.Play.Tests.Civilizations;

/// <summary>What the player of a city sees, when the city learned something from another people.</summary>
public sealed class LearnedBuildingTests
{
    private static readonly Texts English = Texts.Load("en");
    private static readonly Design Villa = new(BuildingType.BrickHouse, Civilization.Egypt);
    private readonly SmallTown _town = new(hasKnowledge: true);

    public LearnedBuildingTests() => _town.Run(1);

    private World World => _town.World;

    private void Teach(params Piece[] pieces) => KnowledgeRules.Change(World, 0, known => pieces.Aggregate(known, (all, piece) =>
        all.With(new(piece, Learning.Full, Way.Trade, 0, null, Holders.None))));

    private PieceCard Card(Piece piece) => KnowledgeWords.Page(World, English).Single(card => card.Piece == piece);

    [Fact]
    public void The_menu_gets_one_more_page_after_the_first_building_of_others()
    {
        Assert.Empty(BuildMenu.PageOf(World, 2).Entries);
        Assert.Equal(0, BuildMenu.Next(World, 2));
        Teach(Piece.WalledGarden, Piece.Bricks);

        // The bricks are Roman, so they stay on the page of the city.
        Assert.Equal([Villa], BuildMenu.PageOf(World, 2).Entries.Select(entry => entry.Design));
        Assert.Equal(2, BuildMenu.Next(World, 2));
        Assert.Equal(KeyTime.ThirdPage, KeyActions.Of(Villa)!.At);
    }

    [Fact]
    public void The_plan_the_order_and_the_change_keep_the_Egyptian_way()
    {
        Teach(Piece.WalledGarden);
        var draft = Draft.At(World, Villa, SmallTown.At(30, 30), 0);
        Assert.True(draft.Fits);
        Assert.Equal((Civilization.Egypt, 7, 9), (draft.Building.Builders, draft.Building.Columns, draft.Building.Rows));
        Assert.Equal(draft.Building, Assert.Single(Waiting.Drafts(World, [draft.Order])).Building);
        Assert.Equal("egypt/villa", ModelNames.Of(draft.Building.Type, draft.Building.Builders));
        Assert.Equal(PeopleKinds.Of(Civilization.Egypt).Of(BuildingType.BrickHouse).Cost, BuildMenu.KindOf(World, Villa).Cost);
        var hut = _town.Building(BuildingType.Hut, 10, 10);
        Assert.Equal([new Replace(hut.Id, BuildingType.BrickHouse, Civilization.Egypt)], Replacing.Of(World, [hut.Id], Villa).Response.Orders);
    }

    [Fact]
    public void The_name_says_whose_building_it_is()
    {
        var villa = Culture.Plan(World, Villa, 30, 30, 0);
        Assert.Equal("Egyptian villa", BuildingWords.Name(World, English, villa));
        Assert.Equal("Brick house", BuildingWords.Name(World, English, Culture.Plan(World, BuildingType.BrickHouse, 30, 30, 0)));

        // Nobody can learn a hut, so an old Egyptian house has only its own name.
        Assert.Equal("House", BuildingWords.Name(World, English, Culture.Plan(World, new(BuildingType.Hut, Civilization.Egypt), 30, 30, 0)));
        foreach (var texts in Texts.Languages.Select(Texts.Load))
        {
            Assert.All(BuildMenu.Pages[2].Entries, entry => Assert.True(texts.Has(BuildingWords.KeyOf(entry.Design)), BuildingWords.KeyOf(entry.Design)));
        }
    }

    [Fact]
    public void The_page_shows_the_price_of_the_own_people_and_a_piece_of_others_only_with_its_trade()
    {
        Assert.StartsWith("School: 10 lessons", Card(Piece.Writing).Ways[0]);
        Assert.DoesNotContain(KnowledgeWords.Page(World, English), card => card.Piece == Piece.WalledGarden);
        KnowledgeRules.Change(World, 0, known => known.With(new(Piece.WalledGarden, Learning.Full / 2, Way.Trade, -1, null, Holders.None)));
        var card = Card(Piece.WalledGarden);
        Assert.StartsWith("Trade: 3 days", Assert.Single(card.Ways));
        Assert.Equal(["The shaduf"], card.Needs);
        Assert.Equal("It opens: Egyptian villa", card.Gives);
        Assert.StartsWith("The city does not know this yet: The walled garden.", KnowledgeWords.Missing(World, English, Villa));

        var egypt = new SmallTown(hasKnowledge: true);
        Culture.Settle(egypt.World, Civilization.Egypt);
        egypt.Run(1);
        var pages = KnowledgeWords.Page(egypt.World, English.In(Civilization.Egypt));
        Assert.StartsWith("School: 6 lessons", pages.Single(item => item.Piece == Piece.Writing).Ways[0]);
        Assert.Equal("It opens: Villa", pages.Single(item => item.Piece == Piece.WalledGarden).Gives);
        Assert.DoesNotContain(pages, item => item.Piece == Piece.Bricks);
    }
}
