using Terra.Play.Goods;
using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Farming;
using Terra.Sim.Goods;
using Terra.Sim.Work;

namespace Terra.Play.Words;

/// <summary>A calm warning. A click on it goes to the thing.</summary>
/// <param name="Text">The words.</param>
/// <param name="Target">The thing that needs help.</param>
/// <param name="Build">The building that would help, or null.</param>
public sealed record Notice(string Text, int Target, BuildingType? Build = null);

/// <summary>The city in numbers and words.</summary>
public static class CityWords
{
    private const int SiteWaits = 90 * World.TicksPerSecond;
    private const int MostNotices = 3;

    public static readonly IReadOnlyList<string> Seasons = ["spring", "summer", "autumn", "winter"];

    /// <summary>Such as "Spring, year 1".</summary>
    public static string Date(Texts texts, long now) =>
        texts["date", texts[$"season.{Seasons[(int)(now / Calendar.TicksPerDay % Calendar.DaysPerYear)]}"], (now / Calendar.TicksPerYear) + 1];

    /// <summary>The part of the season that is over, from 0 to 1.</summary>
    public static float SeasonShare(long now) => now % Calendar.TicksPerDay / (float)Calendar.TicksPerDay;

    /// <summary>The adults with no workplace. They carry and build.</summary>
    public static IReadOnlyList<int> Free(World world) => [.. Adults(world).Where(id => !world.Has<Job>(new(id)))];

    /// <summary>The adults who do nothing useful at this moment.</summary>
    public static IReadOnlyList<int> Idle(World world) =>
        [.. Adults(world).Where(id => !world.Has<Errand>(new(id)) && !world.Has<Controlled>(new(id)) && !world.Has<Stay>(new(id)) && !HasTask(world, new(id)))];

    /// <summary>What the player should know, the most important first. It is never more than three lines.</summary>
    public static IReadOnlyList<Notice> Notices(World world, Texts texts)
    {
        List<Notice> notices = [];
        var free = CityGoods.Free(world);
        foreach (var (entity, site) in world.All<Site>())
        {
            var type = world.Get<Building>(entity).Type;
            if (type == BuildingType.Road || world.Now - site.Since < SiteWaits || Construction.CanBuild(world, entity) || !Construction.IsClear(world, entity))
            {
                continue;
            }
            foreach (var good in GoodKinds.All.Where(good => Storage.Room(world, entity, good) > 0 && free[good] == 0).Take(1))
            {
                var help = Maker(good) is { } maker && !world.All<Building>().Any(item => item.Component.Type == maker) ? maker : (BuildingType?)null;
                notices.Add(new(
                    texts[help is null ? "notice.site-waits" : $"notice.needs.{help}", texts[$"building.{type}"], texts[$"good.{good}"]], entity.Id, help));
            }
        }
        foreach (var (entity, building) in world.All<Building>())
        {
            if (building.Kind.Jobs > 0 && Storage.IsReady(world, entity) && HireSystem.Workers(world, entity).Count == 0)
            {
                notices.Add(new(texts["notice.no-workers", texts[$"building.{building.Type}"]], entity.Id));
            }
            else if (Storage.IsStore(world, entity))
            {
                foreach (var good in GoodKinds.All.Where(good => GoodKinds.Of(good).Stored && Storage.Room(world, entity, good) <= 0).Take(1))
                {
                    notices.Add(new(texts["notice.store-full", texts[$"good.{good}"]], entity.Id));
                }
            }
        }
        return [.. notices.DistinctBy(notice => notice.Text).Take(MostNotices)];
    }

    // Where the material for a site comes from.
    private static BuildingType? Maker(Good good) => good switch
    {
        Good.Stone => BuildingType.Quarry,
        Good.Wood => BuildingType.WoodCamp,
        _ => null,
    };

    private static IEnumerable<int> Adults(World world) =>
        world.All<Citizen>().Where(item => Body.IsAdult(item.Component, world.Now)).Select(item => item.Entity.Id);

    // A walk by an order has no errand, but the person does what the player asked.
    private static bool HasTask(World world, Entity person) =>
        world.TryGet<Doing>(person, out var doing) && doing.Act.Deed is not (Deed.Wait or Deed.Walk);
}
