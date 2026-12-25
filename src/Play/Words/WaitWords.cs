using Terra.Play.Cities;
using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Knowledge;
using Terra.Sim.Pastimes;
using Terra.Sim.Work;

namespace Terra.Play.Words;

/// <summary>Why somebody does no work now: the shelf is full, a good is missing, or it is evening.</summary>
internal static class WaitWords
{
    // The rules begin no far work so late in the day.
    private const int Late = Clock.NightStart * 7 / 8;

    public static string Of(World world, Texts texts, Entity person)
    {
        if (!world.Has<Visit>(person) && world.TryGet<Doing>(person, out var doing) && doing.Act.Deed is not (Deed.Wait or Deed.Walk or Deed.Enter or >= Deed.Browse))
        {
            // The plan never does this with no errand, so the player asked for it.
            return texts["why.order"];
        }
        if (Clock.IsNight(world.Now))
        {
            return texts["why.evening"];
        }
        if (!Body.IsAdult(world.Get<Citizen>(person)!, world.Now))
        {
            return texts["why.child"];
        }
        if (world.TryGet<Job>(person, out var job) && AtWork(world, texts, person, new(job.Workplace)) is { } reason)
        {
            return reason;
        }
        return Clock.TimeOfDay(world.Now) >= Late ? texts["why.late"]
            : Waiting(world, texts) ?? texts["why.no-work"];
    }

    // What stops the own workplace, or null when it is something else.
    private static string? AtWork(World world, Texts texts, Entity person, Entity workplace)
    {
        if (!world.TryGet<Building>(workplace, out var building) || !Storage.IsReady(world, workplace))
        {
            return null;
        }
        var city = Ownership.Of(world, person);
        if (!Terra.Sim.Deposits.Digging.HasLeft(world, building))
        {
            return texts["why.wait.dug-out"];
        }
        if (building.Type is BuildingType.WoodCamp or BuildingType.Quarry && Supply.Of(world, city, building.Type) == SupplyLevel.Plenty)
        {
            return texts["why.wait.plenty"];
        }
        if (world.Has<Sim.Farming.Field>(workplace))
        {
            return texts[Clock.IsWinter(world.Now) && !Supply.HasFieldWork(world, workplace) ? "why.wait.winter" : "why.wait.field"];
        }
        if (building.Kind.Recipe is not { } recipe)
        {
            return null;
        }
        if (recipe.Out != Good.None && Storage.Room(world, workplace, recipe.Out) < Gains.Batch(world, city, recipe))
        {
            return texts["why.wait.full", Storage.Held(world, workplace, recipe.Out), texts[$"units.{recipe.Out}", Storage.Limit(world, workplace, recipe.Out)]];
        }
        foreach (var good in GoodKinds.All)
        {
            if (Storage.Held(world, workplace, good) < recipe.In[good])
            {
                return texts["why.wait.lacks", texts[$"good.{good}"]];
            }
        }
        return null;
    }

    // The oldest site that nobody can build, because the city has not enough goods for it.
    private static string? Waiting(World world, Texts texts)
    {
        var there = SiteWords.There(world);
        foreach (var (site, _) in world.Ours<Site>())
        {
            var lacks = Construction.CanBuild(world, site) ? Amounts.Empty : SiteWords.Lacks(world, site, there);
            if (lacks.Total > 0)
            {
                return texts["why.wait.site", BuildingWords.Price(texts, lacks)];
            }
        }
        return null;
    }
}
