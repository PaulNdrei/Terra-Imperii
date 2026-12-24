using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;
using Terra.Sim.Goods;
using Terra.Sim.Knowledge;

namespace Terra.Play.Civilizations;

/// <summary>The table of the civilizations.</summary>
public static class CivilizationKinds
{
    /// <summary>The civilizations that a player can choose. One with a gap waits, so a player never meets a gap.</summary>
    public static IReadOnlyList<Civilization> Offered { get; } = [.. Enum.GetValues<Civilization>().Where(civilization => Gaps(civilization).Count == 0)];

    /// <summary>
    /// The civilization of the next neighbor: one that this land has the least, so a player meets as many as possible. The
    /// number of the land decides, so the same land always has the same neighbors.
    /// </summary>
    /// <param name="there">The own civilization, and the ones of the neighbors before this one.</param>
    /// <param name="offered">The civilizations that a player can meet.</param>
    /// <param name="number">The number of the land.</param>
    public static Civilization NeighborOf(IReadOnlyList<Civilization> there, IReadOnlyList<Civilization> offered, ulong number)
    {
        var least = offered.Min(each => there.Count(other => other == each));
        Civilization[] rare = [.. offered.Where(each => there.Count(other => other == each) == least)];
        return rare[number % (ulong)rare.Length];
    }

    /// <summary>The definition as it is, with its gaps.</summary>
    public static CivilizationKind Of(Civilization civilization) => civilization switch
    {
        Civilization.Rome => Rome.Kind,
        Civilization.Egypt => Egypt.Kind,
        _ => throw new ArgumentOutOfRangeException(nameof(civilization), civilization, "It has no definition."),
    };

    /// <summary>The definition for the screen. The Roman thing stands in each gap, so an unfinished one can already run.</summary>
    public static CivilizationKind Filled(Civilization civilization)
    {
        var (own, rome) = (Of(civilization), Rome.Kind);
        return own with
        {
            Models = own.Models.Concat(rome.Models.Where(item => !own.Models.ContainsKey(item.Key))).ToDictionary(),
            Music = own.Music ?? rome.Music,
            Cities = own.Cities ?? rome.Cities,
            Clothes = own.Clothes ?? rome.Clothes,
            Palette = own.Palette ?? rome.Palette,
            Frame = own.Frame ?? rome.Frame,
            Horn = own.Horn ?? rome.Horn,
        };
    }

    /// <summary>What it still lacks, such as "model.Mill". A road needs no model: the ground shows it.</summary>
    public static IReadOnlyList<string> Gaps(Civilization civilization) => Gaps(Of(civilization), PeopleKinds.Of(civilization));

    public static IReadOnlyList<string> Gaps(CivilizationKind kind, PeopleKind people)
    {
        (string Name, object? Part)[] parts =
            [("music", kind.Music), ("cities", kind.Cities), ("clothes", kind.Clothes), ("palette", kind.Palette), ("frame", kind.Frame), ("horn", kind.Horn)];
        return
        [
            .. people.Buildings.Where(type => type != BuildingType.Road && !kind.Models.ContainsKey(type)).Select(type => $"model.{type}"),
            .. parts.Where(part => part.Part is null).Select(part => part.Name),
            .. kind.SpecialGoods.Where(good => !Enum.GetNames<Good>().Contains(good)).Select(good => $"good.{good}"),
            .. kind.SpecialKnowledge.Where(piece => !Enum.GetNames<Piece>().Contains(piece)).Select(knowledge => $"knowledge.{knowledge}"),
        ];
    }
}
