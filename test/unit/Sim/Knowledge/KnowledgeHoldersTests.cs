using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Knowledge;
using Terra.Sim.Living;
using Terra.Sim.Notices;
using Terra.Sim.Tests.Living;
using Terra.Sim.Work;
using Xunit;
using static Terra.Sim.Tests.Living.Settlers;

namespace Terra.Sim.Tests.Knowledge;

/// <summary>Who holds a piece, and what a school does when the people need its goods.</summary>
public sealed class KnowledgeHoldersTests
{
    private readonly SmallTown _town = new(hasKnowledge: true);

    private Learning Find(Piece piece) => KnowledgeRules.Of(_town.World)!.Find(piece)!;

    [Fact]
    public void Hungry_people_eat_the_bread_of_the_school_and_the_lessons_stop()
    {
        var school = _town.Building(BuildingType.School, 30, 34, 2, (Good.Bread, 12), (Good.Wood, 4));
        for (var i = 0; i < 6; i++)
        {
            _town.Settler(28 + i, 32, needs: Needs.Fresh with { Food = Needs.Fresh.Food / 4 });
        }
        _town.World.Set(_town.Settler(30, 31), new Job(school.Id, true));
        _town.Until(() => _town.Stored(school, Good.Bread) == 0, Day);
        Assert.Equal(4, _town.Total(Good.Wood)); // A lesson burns a log too, so there was none.
        Assert.Empty(KnowledgeRules.Of(_town.World)!.Pieces.Items);
    }

    [Fact]
    public void Children_keep_what_they_learned_in_the_school()
    {
        var teacher = _town.Settler(30, 30);
        var child = _town.Settler(31, 30, 8);
        _town.Run(1);
        Discovery.Add(_town.World, 0, PieceKinds.Of(Piece.Writing), Learning.Full, Way.School, teacher, () => [teacher.Id, child.Id]);
        Memory.PassOn(_town.World, 0);
        Assert.Equal([teacher.Id, child.Id], Find(Piece.Writing).Holders.People);
        Assert.Empty(Memory.AtRisk(_town.World));
        _town.World.Destroy(teacher);
        Assert.Equal(child.Id, Memory.AtRisk(_town.World).Single().Last);
    }

    [Fact]
    public void The_person_of_the_story_knows_the_piece_also_as_a_beginner()
    {
        for (var i = 0; i < 4; i++)
        {
            _town.World.Set(_town.Settler(28 + i, 32), Skills.None.After(Skill.Baking, 5_000));
        }
        var beginner = _town.Settler(34, 32);
        _town.Run(1);
        Discovery.Practice(_town.World, beginner, Skill.Baking, PieceKinds.Of(Piece.DomeOven).Practice);
        Assert.Equal(beginner.Id, Find(Piece.DomeOven).Finder!.Person);
        Assert.Contains(beginner.Id, Find(Piece.DomeOven).Holders.People);
    }

    [Fact]
    public void An_empty_city_does_not_count_the_time_to_forget()
    {
        _town.Run(1);
        KnowledgeRules.Change(_town.World, 0, known => known.With(new(Piece.Weights, Learning.Full, Way.Trade, 0, null, Holders.None, 0)));
        _town.WaitUntil(1_201);
        Assert.Equal(1_200, Find(Piece.Weights).LostAt);
        Assert.DoesNotContain(_town.World.All<Notice>(), item => item.Component.Kind == NoticeKind.Forgotten);
    }
}
