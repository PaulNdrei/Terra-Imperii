using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Moods;
using Terra.Sim.Notices;
using RuleNotice = Terra.Sim.Notices.Notice;

namespace Terra.Play.Words;

/// <summary>Turns the notices of the rules into words, with the thing or the person that shows the problem best.</summary>
internal static class RuleNotices
{
    // The rules keep news for a day. On the screen, good news is short, and a loss stays a little longer.
    private const int GoodNews = 120 * World.TicksPerSecond;
    private const int SadNews = 300 * World.TicksPerSecond;
    private const int Kept = Calendar.TicksPerDay;

    /// <summary>The problems that go on.</summary>
    public static IEnumerable<Notice> Problems(World world, Texts texts) => Say(world, texts, notice => notice.Until == 0);

    /// <summary>What happened a short time ago.</summary>
    public static IEnumerable<Notice> News(World world, Texts texts) =>
        Say(world, texts, notice => notice.Until > 0 && IsFresh(world, notice));

    private static IEnumerable<Notice> Say(World world, Texts texts, Func<RuleNotice, bool> isWanted) =>
        world.All<RuleNotice>().Select(item => item.Component).Where(isWanted)
            .OrderBy(notice => notice.Kind).Select(notice => Say(world, texts, notice));

    private static bool IsFresh(World world, RuleNotice notice) =>
        world.Now < notice.Until - Kept + (notice.Severity == Severity.Info ? GoodNews : SadNews);

    private static Notice Say(World world, Texts texts, RuleNotice notice)
    {
        var help = Help(world, notice.Kind);
        var text = notice.Kind switch
        {
            // With hungry people, the days of food are not the news. The food can also be too far away.
            NoticeKind.LittleFood when notice.Count > 0 => texts["notice.Hungry", notice.Count],
            NoticeKind.LittleFood => texts[notice.Key, CityWords.Days(texts, Pantry.FoodDays(world))],
            _ => texts[notice.Key, notice.Count],
        };
        return new(
            help is null ? text : $"{text}. {texts[$"notice.help.{help}"]}",
            Person(world, notice) ?? notice.Place, help, notice.Severity, notice.At, notice.Key);
    }

    // A person who suffers says more than a place on the ground: the panel shows the reasons.
    private static int? Person(World world, RuleNotice notice) => notice.Kind switch
    {
        NoticeKind.Unhappy => world.All<Mood>().Where(item => MoodWords.ThinksOfLeaving(world, item.Entity.Id))
            .OrderBy(item => item.Component.LowSince).Select(item => (int?)item.Entity.Id).FirstOrDefault(),
        NoticeKind.LittleFood when notice.Count > 0 => First(world, needs => needs.Food),
        NoticeKind.Thirsty => First(world, needs => needs.Water),
        NoticeKind.Freezing => First(world, needs => needs.Warmth),
        NoticeKind.NoHome => world.All<Needs>().Where(item => !world.Has<Resident>(item.Entity) && !world.Has<Leaving>(item.Entity))
            .Select(item => (int?)item.Entity.Id).FirstOrDefault(),
        _ => null,
    };

    private static int? First(World world, Func<Needs, int> need) =>
        world.All<Needs>().Where(item => !world.Has<Leaving>(item.Entity) && need(item.Component) == 0)
            .OrderBy(item => item.Component.Health).Select(item => (int?)item.Entity.Id).FirstOrDefault();

    // The building that ends the problem, if nobody builds it already.
    private static BuildingType? Help(World world, NoticeKind kind)
    {
        return kind switch
        {
            NoticeKind.NoHome or NoticeKind.HomesFull => IsPlanned(type => HomeKinds.Of(type) is not null) ? null : BuildingType.Hut,
            NoticeKind.WaterFar => IsPlanned(type => type == BuildingType.Well) ? null : BuildingType.Well,
            _ => null,
        };

        bool IsPlanned(Func<BuildingType, bool> isWanted) =>
            world.All<Building>().Any(item => world.Has<Site>(item.Entity) && isWanted(item.Component.Type));
    }
}
