using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Goods;

namespace Terra.Sim.History;

/// <summary>
/// The goods of the first city that appeared and went away since the start. The stock of today is always the stock of the
/// start, plus <paramref name="Made"/> and <paramref name="Got"/>, minus <paramref name="Used"/> and <paramref name="Given"/>.
/// </summary>
/// <param name="Made">Grown, cut, dug, baked, or taken back from a building that goes away.</param>
/// <param name="Used">Eaten, burned, built into a wall, or turned into another good.</param>
/// <param name="Got">What people of another city brought, or gave to our people.</param>
/// <param name="Given">What went to another city.</param>
public sealed record GoodsLog(Amounts Made, Amounts Used, Amounts Got, Amounts Given)
{
    public static GoodsLog Empty { get; } = new(Amounts.Empty, Amounts.Empty, Amounts.Empty, Amounts.Empty);

    public static GoodsLog Of(World world) => world.All<GoodsLog>() is [var item, ..] ? item.Component : Empty;

    internal static void Make(World world, int city, Good good, int amount) =>
        Change(world, city, amount, log => log with { Made = log.Made.With(good, amount) });

    internal static void Use(World world, int city, Good good, int amount) =>
        Change(world, city, amount, log => log with { Used = log.Used.With(good, amount) });

    internal static void Use(World world, int city, Amounts goods)
    {
        foreach (var good in GoodKinds.All)
        {
            Use(world, city, good, goods[good]);
        }
    }

    /// <summary>Goods go from a building or a pile into hands. A person of another city takes them away from us.</summary>
    internal static void Take(World world, Entity from, int city, Good good, int amount)
    {
        if (world.Has<Site>(from))
        {
            Make(world, city, good, amount);
            return;
        }
        Pass(world, Ownership.Of(world, from), city, good, amount);
    }

    /// <summary>Goods go from hands into a building. In a site, they are walls from now on.</summary>
    internal static void Put(World world, int city, Entity to, Good good, int amount)
    {
        if (world.Has<Site>(to))
        {
            Use(world, city, good, amount);
            return;
        }
        Pass(world, city, Ownership.Of(world, to), good, amount);
    }

    internal static void Pass(World world, int from, int to, Good good, int amount)
    {
        // Soldiers pick up the arms of the dead. That is no trade, and no chart shows them.
        if (from == to || GoodKinds.IsArm(good))
        {
            return;
        }
        Change(world, from, amount, log => log with { Given = log.Given.With(good, amount) });
        Change(world, to, amount, log => log with { Got = log.Got.With(good, amount) });
    }

    // Nobody reads the history of another city.
    private static void Change(World world, int city, int amount, Func<GoodsLog, GoodsLog> change)
    {
        if (city == Ownership.FirstCity && amount > 0)
        {
            world.Set(CityHistory.Keeper(world), change(Of(world)));
        }
    }
}
