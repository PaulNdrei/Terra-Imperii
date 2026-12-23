using Terra.Play.Knowledge;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;
using Terra.Sim.Goods;
using Terra.Sim.Knowledge;
using Terra.Sim.Notices;
using Terra.Sim.Orders;
using Terra.Sim.Tests;
using Terra.Sim.Tests.Living;
using Xunit;

namespace Terra.Play.Tests;

public sealed class KnowledgeWordTests
{
    private static readonly Texts English = Texts.Load("en");
    private readonly SmallTown _town = new(hasKnowledge: true);

    private PieceCard Card(Piece piece) => KnowledgeWords.Page(_town.World, English).Single(card => card.Piece == piece);

    private void Know(params Learning[] pieces) => KnowledgeRules.Change(_town.World, 0, known => pieces.Aggregate(known, (all, piece) => all.With(piece)));

    private string[] News(NoticeKind kind) => [.. CityWords.Notices(_town.World, English).Where(notice => notice.Key == $"notice.{kind}").Select(notice => notice.Text)];

    [Fact]
    public void The_page_says_what_is_known_what_is_near_and_why()
    {
        var baker = _town.Settler(30, 30);
        _town.Run(1);
        _town.Order(new Study(Piece.Arch));
        Know(new Learning(Piece.Mortar, Learning.Full, Way.Practice, 5, new(baker.Id, 0, 0), new([baker.Id])), new Learning(Piece.DomeOven, Learning.Full / 4, Way.Idea, -1, null, Holders.None));
        _town.Run(1);
        var (known, near, far) = (Card(Piece.Mortar), Card(Piece.DomeOven), Card(Piece.Arch));
        Assert.Equal((Nearness.Known, Nearness.Near, Nearness.Far), (known.Nearness, near.Nearness, far.Nearness));
        Assert.Equal($"{PersonWords.Name(_town.World, English, baker.Id)} found it at work", known.Story);
        Assert.Equal((0.25f, "One sack of flour gives 7 loaves, not 6"), (near.Share, near.Gives));
        Assert.Equal(["Wedges for stone"], far.Needs);
        Assert.True(far.IsWish);
        Assert.Equal("It opens: Temple", far.Gives);
        Assert.Equal("School: 18 lessons, with 18 logs and 54 loaves.", far.Ways[0]);
        Assert.Equal(3, far.Ways.Count);
        Assert.Equal(20, KnowledgeWords.Page(_town.World, English).Count);
        Assert.Empty(KnowledgeWords.Page(new SmallTown().World, English));
    }

    [Fact]
    public void The_gain_of_a_second_piece_counts_from_the_first_one()
    {
        _town.Run(1);
        Know(new Learning(Piece.SeedRows, Learning.Full, Way.School, 0, null, Holders.None));
        Assert.Equal("In ten minutes of work, a person sows 250 plots, not 200", Card(Piece.SeedRows).Gives);
        Assert.Equal("In ten minutes of work, a person sows 300 plots, not 250", Card(Piece.Plough).Gives);
        Assert.Equal("In ten minutes of work, a full school gives 25 lessons, not 20", Card(Piece.Writing).Gives);
    }

    [Fact]
    public void A_building_that_nobody_knows_says_what_is_missing_and_how_to_get_it()
    {
        _town.Run(1);
        Assert.Equal(
            "The city does not know this yet: Fired bricks. First: Lime mortar. School: 12 lessons, with 12 logs and 36 loaves. Practice: Building. It counts after the first step. Trade: 6 days with carriers from a neighbor who knows it. They teach one thing at a time.",
            KnowledgeWords.Missing(_town.World, English, BuildingType.BrickHouse));
        Know(new Learning(Piece.Bricks, Learning.Full / 2, Way.School, -1, null, Holders.None));
        Assert.Contains("School: 6 lessons, with 6 logs and 18 loaves.", KnowledgeWords.Missing(_town.World, English, BuildingType.BrickHouse)!);
        Assert.Contains("Trade: 3 days", KnowledgeWords.Missing(_town.World, English, BuildingType.BrickHouse)!);
        Assert.Null(KnowledgeWords.Missing(_town.World, English, BuildingType.Hut));
        Assert.Null(KnowledgeWords.Missing(new SmallTown().World, English, BuildingType.BrickHouse));
    }

    [Fact]
    public void The_news_names_the_person_also_after_the_death()
    {
        var baker = _town.Settler(30, 30);
        var other = _town.Settler(31, 30);
        _town.Run(1);
        var name = PersonWords.Name(_town.World, English, baker.Id);
        Discovery.Add(_town.World, 0, PieceKinds.Of(Piece.DomeOven), Learning.Full, Way.Idea, baker, () => [baker.Id]);
        _town.World.Destroy(baker);
        Assert.Equal([$"New knowledge: The dome oven. It was an idea of {name}. One sack of flour gives 7 loaves, not 6"], News(NoticeKind.Learned));
        Assert.Equal(0, CityWords.Notices(_town.World, English).Single(notice => notice.Key == "notice.Learned").Target);
        Discovery.Add(_town.World, 0, PieceKinds.Of(Piece.Wedges), Learning.Full, Way.Trade, other, () => [other.Id]);
        Assert.StartsWith("The city learned 2 new things. The last one: ", News(NoticeKind.Learned)[0]);
        _town.Run(100);
        Assert.Contains("Nobody alive knows this: The dome oven", News(NoticeKind.KnowledgeFades)[0]);
        Assert.EndsWith("Also in danger: 1 more", News(NoticeKind.KnowledgeFades)[0]);
        _town.Building(BuildingType.School, 20, 20);
        Assert.Empty(News(NoticeKind.KnowledgeFades));
    }

    [Fact]
    public void No_sentence_of_the_feature_shows_a_key_or_an_empty_place()
    {
        var person = _town.Settler(30, 30);
        var school = _town.Building(BuildingType.School, 20, 20);
        _town.World.Set(person, new Sim.Work.Job(school.Id, true));
        _town.Run(1);
        foreach (var texts in Texts.Languages.Select(Texts.Load))
        {
            List<string> all = [BuildingWords.State(_town.World, texts, school.Id), BuildingWords.Recipe(_town.World, texts, BuildingKinds.Of(BuildingType.School, Civilization.Rome))!, PersonWords.Job(_town.World, texts, person.Id)];
            foreach (var card in KnowledgeWords.Page(_town.World, texts))
            {
                all.AddRange([card.Name, card.Gives, .. card.Ways, .. card.Needs]);
            }
            foreach (var kind in (NoticeKind[])[NoticeKind.Learned, NoticeKind.NewIdea, NoticeKind.Forgotten, NoticeKind.KnowledgeFades])
            {
                foreach (var count in (int[])[1, 3])
                {
                    all.Add(KnowledgeWords.Say(_town.World, texts, new(kind, Severity.Info, new(0, 0), kind == NoticeKind.NewIdea ? person.Id : 1, count, 0, 1)));
                }
            }
            Assert.All(all, text => Assert.DoesNotMatch(@"[a-z]\.[A-Z]|\{|^$", text));
        }
        Assert.Equal("1 log and 3 loaves → 1 lesson", BuildingWords.Recipe(_town.World, English, BuildingKinds.Of(BuildingType.School, Civilization.Rome)));
    }

    [Fact]
    public void A_school_says_why_it_waits()
    {
        var school = _town.Building(BuildingType.School, 20, 20);
        _town.World.Set(_town.Settler(30, 30), new Sim.Work.Job(school.Id, true));
        _town.Run(1);
        Assert.Equal("The homes need the bread first", BuildingWords.State(_town.World, English, school.Id));
        Know([.. PieceKinds.All.Select(kind => new Learning(kind.Piece, Learning.Full, Way.Old, 0, null, Holders.None))]);
        Assert.StartsWith("The city knows all that is near", BuildingWords.State(_town.World, English, school.Id));
    }
}
