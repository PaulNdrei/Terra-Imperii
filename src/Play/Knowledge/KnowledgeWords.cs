using Terra.Play.Civilizations;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Knowledge;
using NoticeKind = Terra.Sim.Notices.NoticeKind;
using RuleNotice = Terra.Sim.Notices.Notice;

namespace Terra.Play.Knowledge;

/// <summary>How far a piece is from the city.</summary>
public enum Nearness : byte
{
    Known,

    /// <summary>The city can learn it now.</summary>
    Near,

    /// <summary>Something else comes first.</summary>
    Far,
}

/// <summary>What the page shows for one piece.</summary>
/// <param name="Piece">The piece.</param>
/// <param name="Realm">Its family.</param>
/// <param name="Name">The name.</param>
/// <param name="Nearness">Known, near or far.</param>
/// <param name="Share">How much of it is done, from 0 to 1.</param>
/// <param name="Gives">What it opens or makes better, with both numbers.</param>
/// <param name="Ways">Each way to learn it, with its price.</param>
/// <param name="Needs">The names of the pieces that come first and are missing.</param>
/// <param name="Story">Who brought it, or null before that.</param>
/// <param name="IsWish">The player chose it for the school.</param>
public sealed record PieceCard(
    Piece Piece, Realm Realm, string Name, Nearness Nearness, float Share, string Gives, IReadOnlyList<string> Ways, IReadOnlyList<string> Needs,
    string? Story, bool IsWish);

/// <summary>Says what the city knows, what is near, and why.</summary>
public static class KnowledgeWords
{
    /// <summary>All pieces that the city can find or already has, or nothing when the feature is off.</summary>
    public static IReadOnlyList<PieceCard> Page(World world, Texts texts) => KnowledgeRules.Of(world) is not { } known ? [] :
    [
        .. PieceKinds.All.Where(kind => known.Find(kind.Piece) != null || Culture.PeopleOf(world).Row(kind.Piece) is not null)
            .Select(kind => Card(world, texts, known, kind)),
    ];

    public static string Name(Texts texts, Piece piece) => texts[$"piece.{piece}"];

    /// <summary>Why the city cannot make this building and how it can learn it, or null when it knows how.</summary>
    public static string? Missing(World world, Texts texts, Design design)
    {
        if (KnowledgeRules.Of(world) is not { } known)
        {
            return null;
        }
        // One piece is enough, so the text names the one that comes first.
        var openers = Books.Openers(Culture.Of(world), design.Type, design.People ?? Culture.Of(world));
        if (openers.Any(kind => known.Knows(kind.Piece)) || openers.MaxBy(kind => known.Find(kind.Piece)?.Progress ?? 0) is not { } kind)
        {
            return null;
        }
        var card = Card(world, texts, known, kind);
        var first = card.Needs.Count == 0 ? "" : $" {texts["knowledge.first", string.Join(texts["and"], card.Needs)]}";
        return $"{texts["knowledge.missing", card.Name]}.{first} {string.Join(" ", card.Ways)}";
    }

    /// <summary>What the piece gives. A gain counts from what the city has now.</summary>
    public static string Gives(World world, Texts texts, PieceKind kind)
    {
        if (Books.Opens(Culture.Of(world), kind) is { } design)
        {
            return texts["knowledge.opens", BuildingWords.Name(texts, design)];
        }
        var now = Gains.Percent(world, Ownership.FirstCity, kind.Gain);
        var before = KnowledgeRules.Knows(world, kind.Piece) ? now - kind.Percent : now;
        return texts[$"gain.{kind.Gain}", Gains.Shown(kind.Gain, before, Culture.Of(world)), Gains.Shown(kind.Gain, before + kind.Percent, Culture.Of(world))];
    }

    /// <summary>Who brought a piece and how. The words outlive the person.</summary>
    public static string Story(World world, Texts texts, Learning piece)
    {
        var who = piece.Finder is { } finder
            ? CivilizationKinds.Of(Culture.Of(world)).Names.Of(texts, finder.Person, finder.Sex == Sex.Female, finder.Father)
            : texts["knowledge.somebody"];
        return texts[$"knowledge.by.{piece.By}", who];
    }

    /// <summary>The words of the news and of the warning.</summary>
    public static string Say(World world, Texts texts, RuleNotice notice)
    {
        var known = KnowledgeRules.Of(world)?.Pieces.Items ?? [];
        switch (notice.Kind)
        {
            case NoticeKind.Learned when known.Where(item => item.IsKnown).MaxBy(item => item.At) is { } last:
                var kind = PieceKinds.Of(last.Piece);
                var gives = Books.Opens(Culture.Of(world), kind) is { } design ? texts["knowledge.now", BuildingWords.Name(texts, design)] : Gives(world, texts, kind);
                return notice.Count == 1
                    ? texts["notice.Learned.story", Name(texts, last.Piece), Story(world, texts, last), gives]
                    : texts[notice.Key, notice.Count, Name(texts, last.Piece)];
            case NoticeKind.NewIdea when notice.Count == 1 && world.Has<Citizen>(new(notice.Place)):
                return texts["notice.NewIdea.name", PersonWords.Name(world, texts, notice.Place)];
            case NoticeKind.Forgotten when notice.Count == 1:
                return texts[Culture.PeopleOf(world).Row((Piece)notice.Place) is null ? "notice.Forgotten.others" : "notice.Forgotten.name", Name(texts, (Piece)notice.Place)];
            case NoticeKind.KnowledgeFades when Memory.AtRisk(world) is [var (piece, person), ..]:
                // The most urgent one has its name, so that the player knows what to do.
                var urgent = person == 0 ? texts["notice.KnowledgeFades.nobody", Name(texts, piece.Piece)]
                    : texts["notice.KnowledgeFades.last", PersonWords.Name(world, texts, person), Name(texts, piece.Piece)];
                return notice.Count > 1 ? $"{urgent}. {texts[notice.Key, notice.Count - 1]}" : urgent;
            default:
                return texts[notice.Key, notice.Count, ""];
        }
    }

    private static PieceCard Card(World world, Texts texts, CityKnowledge known, PieceKind kind)
    {
        var row = Books.Row(Culture.Of(world), kind.Piece);
        var state = known.Find(kind.Piece);
        var nearness = state is { IsKnown: true } ? Nearness.Known : KnowledgeRules.IsNear(known, row) ? Nearness.Near : Nearness.Far;
        return new(
            kind.Piece, kind.Realm, Name(texts, kind.Piece), nearness, (state?.Progress ?? 0) / (float)Learning.Full,
            Gives(world, texts, kind), nearness == Nearness.Known ? [] : Ways(world, texts, row, state?.Progress ?? 0, nearness == Nearness.Near),
            [.. row.Needs.Where(need => !known.Knows(need)).Select(need => Name(texts, need))],
            state is { IsKnown: true } ? Story(world, texts, state) : null, known.Study == kind.Piece);
    }

    private static string[] Ways(World world, Texts texts, BookRow row, int progress, bool isNear)
    {
        List<string> ways = [];
        if (Culture.PeopleOf(world).Row(row.Piece) is not null)
        {
            // Only what is missing: other ways and an old knowledge already filled a part.
            var lessons = Learning.StepsLeft(progress, row.Lessons);
            var lesson = BuildingKinds.Of(BuildingType.School, Culture.Of(world)).Recipe!.In;
            var price = GoodKinds.All.Aggregate(Amounts.Empty, (all, good) => all.With(good, lesson[good] * lessons));
            ways.Add(texts["way.School", lessons, BuildingWords.Price(texts, price)]);
            if (row.Practice > 0)
            {
                ways.Add(texts[isNear ? "way.Practice" : "way.Practice.later", texts[$"skill.{row.Skill}"]]);
            }
        }
        if (row.TradeDays > 0)
        {
            ways.Add(texts["way.Trade", Learning.StepsLeft(progress, row.TradeDays)]);
        }
        return [.. ways];
    }
}
