using Terra.Play.Cities;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;

namespace Terra.Play.Diplomacy;

/// <summary>One reason of a part of the relation.</summary>
public sealed record Reason(string Text, int Points, Position? At = null);

/// <summary>One part of the relation: what it is now, what that means, and why.</summary>
/// <param name="Name">The key is <c>relation.</c> and this name.</param>
/// <param name="Value">The points.</param>
/// <param name="Least">The start of the scale.</param>
/// <param name="Word">What the value means for the player.</param>
/// <param name="Level">Good, low or bad for the player.</param>
/// <param name="Change">The change since one day ago.</param>
/// <param name="Past">The last days, the oldest first. The value of now is the last one.</param>
/// <param name="Reasons">The strongest first.</param>
public sealed record RelationMeter(
    string Name, int Value, int Least, string Word, Level Level, int Change, IReadOnlyList<int> Past, IReadOnlyList<Reason> Reasons);

/// <summary>A trade that goes on.</summary>
public sealed record Deal(int Id, Load Brings, Load Takes, string Text, string State);

/// <summary>A gift that one person can carry.</summary>
public sealed record GiftOffer(Load Load, string Text, int Trust);

/// <summary>Everything about one neighbor, for the page of the relation.</summary>
public static class RelationWords
{
    /// <summary>The rules offer trade above this trust.</summary>
    private const int Doubt = -10;

    /// <summary>From here on, the neighbor also brings food in a bad time.</summary>
    private const int Friend = 30;
    private const int Some = 10;
    private const int Much = 25;

    private static readonly Good[] Presents = [Good.Bread, Good.Grain, Good.Wood, Good.Stone];

    /// <summary>The neighbor of the player, or null on a map with no second city.</summary>
    public static int? Neighbor(World world) => world.All<City>().Select(item => (int?)item.Entity.Id).FirstOrDefault();

    public static string Name(World world, int city) => world.Get<City>(new(city)).Name;

    /// <summary>The most important thing, in one sentence.</summary>
    public static string Summary(World world, Texts texts, int city)
    {
        var relation = Relations.Of(world, city, Ownership.FirstCity);
        var name = Name(world, city);
        var open = Grievances.Of(world, city, Ownership.FirstCity).Count(item => item.Grievance.Place != 0 && item.Grievance.Talks != Talks.Settled);
        return MessengerWords.Waiting(world) is not null ? texts["summary.waits", name]
            : relation.LastMessage < 0 ? texts["summary.unknown", name]
            : relation.Stance == Stance.Closed ? texts[open > 0 ? "summary.closed-land" : "summary.closed", name]
            : open > 0 ? texts["summary.land", open, name]
            : relation.Trust >= Friend ? texts["summary.friend", name]
            : relation.Trust <= Doubt ? texts["summary.doubt", name]
            : Deals(world, texts, city).Count > 0 ? texts["summary.trade", name]
            : texts["summary.calm", name];
    }

    /// <summary>For the sign in the top bar.</summary>
    public static Level LevelOf(World world, int city)
    {
        var relation = Relations.Of(world, city, Ownership.FirstCity);
        return relation.Stance == Stance.Closed ? Level.Bad
            : relation.Trust <= Doubt || Grievances.Total(world, city, Ownership.FirstCity) >= Some ? Level.Low
            : Level.Good;
    }

    public static IReadOnlyList<RelationMeter> Meters(World world, Texts texts, int city)
    {
        const int us = Ownership.FirstCity;
        var relation = Relations.Of(world, city, us);
        var past = RelationDiary.Of(world, city, us);
        var wrongs = Grievances.Of(world, city, us).Select(item => item.Grievance).OrderByDescending(item => item.Points)
            .Select(wrong => new Reason(Wrong(world, texts, wrong), wrong.Points, wrong.At)).ToArray();
        IReadOnlyList<Reason> Why(RelationPart part) =>
        [
            .. relation.Reasons.Items.Where(reason => reason.Part == part && reason.Points != 0)
                .OrderByDescending(reason => Math.Abs(reason.Tenths)).Select(reason => new Reason(texts[reason.Key], reason.Points)),
        ];
        RelationMeter Meter(string name, int value, int least, int step, Level level, Func<RelationMark, int> of, IReadOnlyList<Reason> why)
        {
            int[] all = [.. past.Select(of), value];
            return new(name, value, least, texts[$"level.{name}.{step}"], level, value - all[Math.Max(0, all.Length - 1 - RelationDiary.PerDay)], all, why);
        }
        var grievances = Grievances.Total(world, city, us);
        return
        [
            Meter("Trust", relation.Trust, -100, relation.Trust <= Doubt ? 0 : relation.Trust < Friend ? 1 : 2,
                relation.Trust <= Doubt ? Level.Bad : relation.Trust < Friend ? Level.Low : Level.Good, mark => mark.Trust, Why(RelationPart.Trust)),
            Meter("Fear", relation.Fear, 0, Step(relation.Fear), Level.Low, mark => mark.Fear, Why(RelationPart.Fear)),
            Meter("Trade", relation.Trade, 0, Step(relation.Trade), relation.Trade >= Some ? Level.Good : Level.Low, mark => mark.Trade, Why(RelationPart.Trade)),
            Meter("Grievances", grievances, 0, Step(grievances),
                grievances >= Much ? Level.Bad : grievances >= Some ? Level.Low : Level.Good, mark => mark.Grievances, wrongs),
        ];
    }

    public static IReadOnlyList<Deal> Deals(World world, Texts texts, int city) =>
    [
        .. world.All<Agreement>().Where(item => item.Component is { IsAgreed: true, Partner: Ownership.FirstCity } && item.Component.Carrier == city)
            .Select(item => new Deal(
                item.Entity.Id, item.Component.Brings, item.Component.Takes,
                texts["deal", MessengerWords.Units(texts, All(item.Component, item.Component.Brings)), MessengerWords.Units(texts, All(item.Component, item.Component.Takes))],
                item.Component.Missed > 0 ? texts["deal.missed", item.Component.Missed] : texts["deal.done", item.Component.Done])),
    ];

    /// <summary>The gifts that our stores allow. It copies the world for each one, so do not ask in each picture.</summary>
    public static IReadOnlyList<GiftOffer> Gifts(World world, Texts texts, int city) =>
    [
        .. Presents.Select(good => Forecast.GiftOf(world, good)).OfType<Load>()
            .Select(load => new GiftOffer(load, MessengerWords.Units(texts, load), Forecast.OfGift(world, city, load).Trust)),
    ];

    // Two carriers come each day, and the player wants to know what the day brings.
    private static Load All(Agreement agreement, Load load) => load with { Amount = load.Amount * agreement.Carriers };

    private static int Step(int value) => value < Some ? 0 : value < Much ? 1 : 2;

    private static string Wrong(World world, Texts texts, Grievance wrong)
    {
        var zone = texts[$"zone.{wrong.Zone}"];
        if (wrong.Cause == GrievanceCause.Trees)
        {
            return texts["wrong.Trees", zone];
        }
        return world.TryGet<Building>(new(wrong.Place), out var building)
            ? texts["wrong.Building", texts[$"building.{building.Type}"], zone, texts[$"talks.{wrong.Talks}"]]
            : texts["wrong.past", zone];
    }
}
