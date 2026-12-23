using Terra.Play.Cities;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;

namespace Terra.Play.Goods;

/// <summary>Where the units of one good are.</summary>
public readonly record struct Holding(int Stored, int Workshops, int OnTheGround, int InHands)
{
    /// <summary>The number of the top bar: what the city can use. The goods of a building site are already used.</summary>
    public int Total => Stored + Workshops + OnTheGround;
}

/// <summary>Counts the goods of the city for the top bar.</summary>
public static class CityGoods
{
    public static Holding[] Count(World world)
    {
        var stored = new int[GoodKinds.Count];
        var workshops = new int[GoodKinds.Count];
        var ground = new int[GoodKinds.Count];
        var hands = new int[GoodKinds.Count];
        foreach (var (place, stock) in world.Ours<Stock>())
        {
            if (world.Has<Site>(place))
            {
                continue;
            }
            var into = Storage.IsStore(world, place) ? stored : workshops;
            foreach (var good in GoodKinds.All)
            {
                into[(int)good] += stock.Held[good];
            }
        }
        foreach (var (_, pile) in world.Ours<Pile>())
        {
            ground[(int)pile.Good] += pile.Amount;
        }
        foreach (var (_, held) in world.Ours<Hands>())
        {
            hands[(int)held.Load] += held.Amount;
            hands[(int)held.Tool] += 1;
        }
        return [.. Enumerable.Range(0, GoodKinds.Count).Select(good => new Holding(stored[good], workshops[good], ground[good], hands[good]))];
    }

    /// <summary>The goods in the ready stores of any city. A market shows them.</summary>
    public static Amounts InStores(World world, int city)
    {
        var all = Amounts.Empty;
        foreach (var (place, stock) in Ownership.All<Stock>(world, city))
        {
            if (Storage.IsStore(world, place) && Storage.IsReady(world, place))
            {
                all = GoodKinds.All.Aggregate(all, (sum, good) => sum.With(good, stock.Held[good]));
            }
        }
        return all;
    }

    /// <summary>What carriers can bring to a new site, without the goods that a workshop keeps for its own work.</summary>
    public static Amounts Free(World world)
    {
        var free = Amounts.Empty;
        foreach (var (place, stock) in world.Ours<Stock>())
        {
            foreach (var good in GoodKinds.All.Where(good => stock.Held[good] > 0 && Storage.Offers(world, place, good)))
            {
                free = free.With(good, stock.Held[good]);
            }
        }
        return world.Ours<Pile>().Aggregate(free, (all, item) => all.With(item.Component.Good, item.Component.Amount));
    }
}
