using Terra.Play.Cities;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Families;
using Terra.Sim.History;
using Terra.Sim.Homes;
using Terra.Sim.Moods;
using Terra.Sim.Notices;
using Terra.Sim.Work;

namespace Terra.Play.Words;

/// <summary>One condition of the growth, done or missing.</summary>
/// <param name="Part">Which one.</param>
/// <param name="IsMet">The city has it.</param>
/// <param name="Text">The condition with its numbers. A missing one also says how to repair it.</param>
/// <param name="Help">What a click on it does, as with a notice. A done one has nothing to repair.</param>
/// <param name="People">The people who show the problem, for a click. It is empty when a place or a building helps.</param>
public sealed record GrowthLine(GrowthPart Part, bool IsMet, string Text, Notice? Help, IReadOnlyList<int> People);

/// <summary>Why the city grows or stands still. The conditions come from the rules, so both always agree.</summary>
public static class GrowthWords
{
    /// <summary>The four conditions of a new family.</summary>
    public static IReadOnlyList<GrowthLine> Families(World world, Texts texts) => [.. Growth.Families(world).Select(need => Line(world, texts, need, "family"))];

    /// <summary>The conditions of a birth.</summary>
    public static IReadOnlyList<GrowthLine> Births(World world, Texts texts) => [.. Growth.Births(world).Select(need => Line(world, texts, need, "birth"))];

    /// <summary>What comes next, when it is none of the four conditions. It is null while the player can repair one of them.</summary>
    public static string? Outlook(World world, Texts texts, IReadOnlyList<GrowthLine> families) =>
        Relations.IsShunned(world, Ownership.FirstCity) ? texts["growth.doors"]
        : Clock.IsWinter(world.Now) ? texts["growth.winter"]
        : families.All(line => line.IsMet) ? texts["growth.soon"]
        : null;

    /// <summary>No new family can come, so no text may say that all is well.</summary>
    public static bool StandsStill(World world) =>
        Relations.IsShunned(world, Ownership.FirstCity) || Growth.Families(world).Any(need => !need.IsMet);

    /// <summary>The traveller who stands at the store now, or null.</summary>
    public static int? Speaker(World world) =>
        world.All<Traveller>().Where(item => item.Component.Speaks(world)).Select(item => (int?)item.Entity.Id).FirstOrDefault();

    /// <summary>The words of a traveller.</summary>
    public static string Says(World world, Texts texts, int person) => texts[$"traveller.{world.Get<Traveller>(new(person)).Reason}"];

    /// <summary>What repairs the reason of the traveller, or that it is good already.</summary>
    public static string Remedy(World world, Texts texts, int person)
    {
        var reason = world.Get<Traveller>(new(person)).Reason;
        return Families(world, texts).First(line => line.Part == reason).Text;
    }

    private static GrowthLine Line(World world, Texts texts, GrowthNeed need, string who)
    {
        var isFood = need.Part == GrowthPart.Food;
        var (now, wanted) = isFood ? (CityWords.Days(texts, need.Now), CityWords.Days(texts, need.Wanted)) : ($"{Math.Max(0, need.Now)}", $"{need.Wanted}");
        var key = $"growth.{who}.{need.Part}";
        if (need.IsMet)
        {
            return new(need.Part, true, texts[$"{key}.done", now, wanted], null, []);
        }
        // A person who suffers shows more than a place: the panel has the reasons.
        var (advice, build, target, people) = Repair(world, texts, need, who == "birth");
        if (build is { } type && !Culture.PeopleOf(world).Builds(type))
        {
            // These people never make it, so the advice would send the player to look for nothing.
            (advice, build) = ("", null);
        }
        var text = $"{texts[key, now, wanted]}{(advice.Length > 0 ? $". {advice}" : "")}";
        return new(need.Part, false, text, new(text, target, build, Severity.Warning, Key: key), people);
    }

    private static (string Advice, BuildingType? Build, int Target, IReadOnlyList<int> People) Repair(World world, Texts texts, GrowthNeed need, bool isBirth)
    {
        switch (need.Part)
        {
            case GrowthPart.Couple:
                return (texts["growth.advice.Couple"], null, 0, []);
            case GrowthPart.Food:
                return Workplace(world, texts, BuildingType.Farm);
            case GrowthPart.Wood:
                return RuleNotices.Find(world, NoticeKind.NoTrees) is { Severity: Severity.Warning } empty
                    ? (texts["growth.advice.trees"], BuildingType.WoodCamp, empty.Place, [])
                    : Workplace(world, texts, BuildingType.WoodCamp);
            case GrowthPart.Mood:
                return Mood(world, texts, isBirth ? need.Person : 0);
            default:
                if (SiteOf(world, type => HomeKinds.Of(type) is not null) is { } site)
                {
                    return (texts["growth.advice.home-site"], null, site, []);
                }
                // A family that fills a hut alone needs a larger home, and not one more hut.
                var isLarge = isBirth && world.TryGet<Resident>(new(need.Person), out var home) && IsAlone(world, need.Person, home.Home);
                var isLargest = isLarge && world.Get<Building>(new(world.Get<Resident>(new(need.Person)).Home)).Type == BuildingType.BrickHouse;
                return isLargest ? ("", null, need.Person, [])
                    : isLarge ? (texts["growth.advice.large-home"], BuildingType.BrickHouse, need.Person, [])
                    : (texts["notice.help.Hut"], BuildingType.Hut, need.Person, []);
        }
    }

    private static bool IsAlone(World world, int person, int home) =>
        FamilyUnits.All(world, Ownership.FirstCity).First(unit => unit.Any(member => member.Id == person)).Count
            >= world.Ours<Resident>().Count(item => item.Component.Home == home);

    // The strongest bad reason of everybody, or of one couple.
    private static (string, BuildingType?, int, IReadOnlyList<int>) Mood(World world, Texts texts, int mother)
    {
        var couple = mother == 0 ? [] : new[] { mother, Family.Of(world, new(mother)).Partner };
        var asked = HistorySystem.Moods(world).Where(item => mother == 0 || couple.Contains(item.Entity.Id)).ToArray();
        var worst = asked.SelectMany(item => item.Component.Reasons.Items.Where(reason => reason.Value < 0).Select(reason => (item.Entity.Id, Reason: reason)))
            .GroupBy(item => item.Reason.Cause).MinBy(group => group.Sum(item => item.Reason.Value));
        return worst is null ? ("", null, mother, []) : (texts["growth.advice.Mood", texts[new MoodReason(worst.Key, 0).Key]], null, 0, [.. worst.Select(item => item.Id)]);
    }

    // A workplace that nobody built, that is not ready, that has nobody, or that is too small.
    private static (string, BuildingType?, int, IReadOnlyList<int>) Workplace(World world, Texts texts, BuildingType type)
    {
        var ready = world.Ours<Building>().Where(item => item.Component.Type == type && Storage.IsReady(world, item.Entity)).ToArray();
        var empty = ready.FirstOrDefault(item => HireSystem.Workers(world, item.Entity).Count == 0).Entity;
        return empty.Id != 0 ? (texts[$"growth.advice.{type}.empty"], null, empty.Id, [])
            : SiteOf(world, other => other == type) is { } site ? (texts[$"growth.advice.{type}.site"], null, site, [])
            : (texts[ready.Length == 0 ? $"growth.advice.{type}.none" : $"growth.advice.{type}.more"], type, 0, []);
    }

    private static int? SiteOf(World world, Func<BuildingType, bool> isWanted) =>
        world.Ours<Building>().Where(item => isWanted(item.Component.Type) && world.Has<Site>(item.Entity))
            .Select(item => (int?)item.Entity.Id).FirstOrDefault();
}
