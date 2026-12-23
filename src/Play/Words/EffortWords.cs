using Terra.Play.Cities;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Orders;
using Terra.Sim.Work;

namespace Terra.Play.Words;

/// <summary>The one calm choice for a kind of work: less, normal or more.</summary>
public static class EffortWords
{
    /// <summary>In the order of the buttons.</summary>
    public static readonly IReadOnlyList<Effort> All = [Effort.Less, Effort.Normal, Effort.More];

    /// <summary>The choice of now. An order that waits counts too: else a click during a pause shows nothing.</summary>
    public static Effort Of(World world, IReadOnlyList<Order> waiting, BuildingType type) =>
        waiting.OfType<ChooseEffort>().LastOrDefault(order => order.Type == type)?.Effort ?? Efforts.Of(world, Ownership.FirstCity, type);

    /// <summary>The one that a key gives: more, then less, then normal again.</summary>
    public static Effort After(Effort now) => now switch { Effort.Normal => Effort.More, Effort.More => Effort.Less, _ => Effort.Normal };

    /// <summary>What the choice does. Wood and stone also have a stock that follows it.</summary>
    public static string Help(Texts texts, BuildingType type, Effort effort)
    {
        var help = texts[$"effort.{effort}.help"];
        return Made(type) is { } good && effort != Effort.Normal ? $"{help} {texts[$"effort.{effort}.stock", texts[$"good.{good}"]]}" : help;
    }

    /// <summary>
    /// The good that the city has enough of, so nobody makes more of it, or null. It is no problem then that nobody works
    /// there.
    /// </summary>
    public static Good? Enough(World world, BuildingType type) =>
        Made(type) is { } good && Supply.Of(world, Ownership.FirstCity, type) == SupplyLevel.Plenty ? good : null;

    /// <summary>The jobs that wait for somebody. A place whose work nobody needs has none, and less work means one job.</summary>
    public static int OpenJobs(World world, Entity workplace)
    {
        var building = world.Get<Building>(workplace);
        var jobs = Efforts.Of(world, Ownership.FirstCity, building.Type) == Effort.Less ? Math.Min(1, building.Kind.Jobs) : building.Kind.Jobs;
        return Enough(world, building.Type) is null ? Math.Max(0, jobs - HireSystem.Workers(world, workplace).Count) : 0;
    }

    /// <summary>A workplace with nobody, although the city could use its work.</summary>
    public static bool LacksPeople(World world, Entity workplace)
    {
        var building = world.Get<Building>(workplace);
        return building.Kind.Jobs > 0 && Storage.IsReady(world, workplace) && HireSystem.Workers(world, workplace).Count == 0
            && Enough(world, building.Type) is null;
    }

    /// <summary>Another camp is good advice only when the city needs its wood.</summary>
    internal static bool NeedsCamp(World world)
    {
        var level = Supply.Of(world, Ownership.FirstCity, BuildingType.WoodCamp);
        var isLast = RuleNotices.Find(world, Terra.Sim.Notices.NoticeKind.NoTrees) is { Severity: Terra.Sim.Notices.Severity.Warning };
        return level == SupplyLevel.Low || (isLast && level == SupplyLevel.Fine);
    }

    private static Good? Made(BuildingType type) => type switch { BuildingType.WoodCamp => Good.Wood, BuildingType.Quarry => Good.Stone, _ => null };
}
