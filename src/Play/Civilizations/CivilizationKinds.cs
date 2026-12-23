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
    /// The civilization of a neighbor: another one than the own, when a player can meet more than one. The number of the
    /// land decides, so the same land always has the same neighbor.
    /// </summary>
    public static Civilization NeighborOf(Civilization people, IReadOnlyList<Civilization> offered, ulong number)
    {
        Civilization[] others = [.. offered.Where(other => other != people)];
        return others.Length == 0 ? people : others[number % (ulong)others.Length];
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
            Grave = own.Grave ?? rome.Grave,
            Cities = own.Cities ?? rome.Cities,
            Clothes = own.Clothes ?? rome.Clothes,
            Palette = own.Palette ?? rome.Palette,
            Frame = own.Frame ?? rome.Frame,
            Horn = own.Horn ?? rome.Horn,
        };
    }

    /// <summary>What it still lacks, such as "model.Mill". A road needs no model: the ground shows it.</summary>
    public static IReadOnlyList<string> Gaps(Civilization civilization) => Gaps(Of(civilization));

    public static IReadOnlyList<string> Gaps(CivilizationKind kind)
    {
        (string Name, object? Part)[] parts =
            [("music", kind.Music), ("grave", kind.Grave), ("cities", kind.Cities), ("clothes", kind.Clothes), ("palette", kind.Palette), ("frame", kind.Frame), ("horn", kind.Horn)];
        return
        [
            .. Enum.GetValues<BuildingType>().Where(type => type != BuildingType.Road && !kind.Models.ContainsKey(type) && !kind.NeverBuilds.Contains(type)).Select(type => $"model.{type}"),
            .. parts.Where(part => part.Part is null).Select(part => part.Name),
            .. kind.SpecialGoods.Where(good => !Enum.GetNames<Good>().Contains(good)).Select(good => $"good.{good}"),
            .. kind.SpecialKnowledge.Where(piece => !Enum.GetNames<Piece>().Contains(piece)).Select(knowledge => $"knowledge.{knowledge}"),
        ];
    }
}
