using Terra.Play.Cities;
using Terra.Play.Goods;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Work;

namespace Terra.Play.Words;

/// <summary>Why a site has no goods yet: the city lacks them, or somebody only has to carry them.</summary>
public static class SiteWords
{
    /// <summary>What can still go to a site: the goods that carriers may take, and the loads that are already on the way.</summary>
    public static Amounts There(World world) => world.Ours<Hands>().Aggregate(CityGoods.Free(world), (all, item) =>
        item.Component.Load == Good.None ? all : all.With(item.Component.Load, item.Component.Amount));

    /// <summary>
    /// The goods that the city itself lacks for this site. Older sites take their part first, so one stone is never a promise
    /// for two sites.
    /// </summary>
    /// <param name="world">The world.</param>
    /// <param name="site">The site.</param>
    /// <param name="there">See <see cref="There"/>. One look is enough for all sites.</param>
    public static Amounts Lacks(World world, Entity site, Amounts there)
    {
        var lacks = Amounts.Empty;
        foreach (var good in GoodKinds.All)
        {
            var older = world.Ours<Site>().Where(item => item.Entity.Id < site.Id).Sum(item => Math.Max(0, Storage.Room(world, item.Entity, good)));
            var missing = Storage.Room(world, site, good) - Math.Max(0, there[good] - older);
            if (missing > 0)
            {
                lacks = lacks.With(good, missing);
            }
        }
        return lacks;
    }

    /// <summary>
    /// The end of the key and the goods, for a site that nobody can build yet: <c>site-waits</c> for a real lack,
    /// <c>site-comes</c> when somebody carries all of them, <c>site-part</c> for the goods that somebody carries while
    /// the others lie ready, and <c>site-soon</c> when all lie ready.
    /// </summary>
    public static (string Key, string Goods) Waits(World world, Texts texts, Entity site)
    {
        var lacks = Lacks(world, site, There(world));
        if (lacks.Total > 0)
        {
            return ("site-waits", BuildingWords.Price(texts, lacks));
        }
        var loads = world.Ours<Errand>().Select(item => item.Component).Where(errand => errand.Kind == ErrandKind.Haul && errand.To == site.Id).ToArray();
        var (comes, isAll) = (Amounts.Empty, true);
        foreach (var good in GoodKinds.All)
        {
            var room = Storage.Room(world, site, good);
            var load = Math.Min(room, loads.Where(errand => errand.Good == good).Sum(errand => errand.Amount));
            isAll &= load == room;
            comes = load > 0 ? comes.With(good, load) : comes;
        }
        return comes.Total == 0 ? ("site-soon", BuildingWords.StillNeeds(world, texts, site))
            : (isAll ? "site-comes" : "site-part", BuildingWords.Price(texts, comes));
    }
}
