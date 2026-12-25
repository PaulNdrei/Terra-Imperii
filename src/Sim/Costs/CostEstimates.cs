using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Forests;
using Terra.Sim.Goods;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;

namespace Terra.Sim.Costs;

/// <summary>
/// Says how much work a building will cost, before anybody begins it. The pointer, the sites and the computer players ask
/// here. It changes nothing in the world. <c>bun run measure-rules --costs=20</c> compares it with the truth.
/// </summary>
public static class CostEstimates
{
    /// <summary>An average adult works this long in a day: the rest is sleep, food and the walks for them.</summary>
    public const int WorkDay = 3_550;

    /// <summary>The units in the hands of one carrier.</summary>
    private const int Load = 2;

    /// <summary>To take one load and to put it down.</summary>
    private const int Handling = 80;

    // In tenths of a tick for the cost of a way: there with free hands, and back with a load.
    private const int WayAndBack = 22;

    // An average adult does 100 in a tick. The builders also walk to the site and wait, so they need twice the time.
    private const int BuildInTick = 50;

    // Whoever cuts a tree waits until it falls, and walks from one to the next.
    private const int CutInTick = 20;

    /// <summary>The way for a good that nobody in the city has or makes: 80 m of grass.</summary>
    private const int UnknownWay = 400;

    // The real way to a far place costs a search, so only the nearest places in a straight line get one.
    private const int Candidates = 3;

    /// <summary>The work for a building that nobody began yet.</summary>
    /// <param name="world">The world.</param>
    /// <param name="ways">The ways of the people.</param>
    /// <param name="plan">The building with its place.</param>
    /// <param name="cells">The other cells that must be free, such as the field of a farm.</param>
    /// <param name="city">The city that builds it.</param>
    public static CostEstimate Of(World world, Ways ways, Building plan, IReadOnlyList<Cell>? cells = null, int city = Ownership.FirstCity)
    {
        var ground = plan.Cells().Concat(cells ?? []).ToHashSet();
        var trees = world.All<Tree>().Where(item => ground.Contains(Cell.Of(world.Get<Position>(item.Entity)))).Sum(item => Timber.Work(item.Component));
        return Of(world, ways, plan.Entrance, plan.Kind.Cost, plan.Kind.Work, trees, city);
    }

    /// <summary>The work that a site still needs.</summary>
    public static CostEstimate Left(World world, Ways ways, Entity site)
    {
        var building = world.Get<Building>(site);
        var done = world.TryGet<WorkDone>(site, out var work) ? work.Amount : 0;
        var trees = world.All<Felling>().Sum(item => item.Component.Site == site.Id && world.TryGet<Tree>(item.Entity, out var tree) ? Timber.Work(tree) : 0);
        var missing = building.Kind.Cost.Minus(world.Get<Stock>(site).Held);
        return Of(world, ways, building.Entrance, missing, building.Kind.Work - done, trees, Ownership.Of(world, site));
    }

    private static CostEstimate Of(World world, Ways ways, Cell entrance, Amounts goods, int work, int trees, int city)
    {
        var carry = Amounts.Empty;
        foreach (var good in GoodKinds.All)
        {
            if (goods[good] > 0)
            {
                var loads = (goods[good] + Load - 1) / Load;
                carry = carry.With(good, loads * (Handling + (Way(world, ways, entrance, good, city) * WayAndBack / 10)));
            }
        }
        return new(carry, work / BuildInTick, trees / CutInTick);
    }

    /// <summary>The cost of the way from the nearest place that has the good. When no place has it, from the one that makes it.</summary>
    private static int Way(World world, Ways ways, Cell entrance, Good good, int city)
    {
        List<Cell> places = [];
        foreach (var (place, stock) in Ownership.All<Stock>(world, city))
        {
            if (stock.Held[good] > 0 && Storage.Offers(world, place, good))
            {
                places.Add(Reach.Goal(world, place));
            }
        }
        foreach (var (pile, content) in Ownership.All<Pile>(world, city))
        {
            if (content.Good == good)
            {
                places.Add(Reach.Goal(world, pile));
            }
        }
        return Nearest(world, ways, entrance, places) ?? Nearest(world, ways, entrance, Makers(world, good, city)) ?? UnknownWay;
    }

    private static List<Cell> Makers(World world, Good good, int city) =>
        [.. Ownership.All<Building>(world, city).Where(item => Makes(item.Component, good)).Select(item => item.Component.Entrance)];

    // The logs come from the trees, so the row of a wood camp names no good.
    private static bool Makes(Building building, Good good) =>
        building.Kind.Recipe?.Out == good || building.Kind.Gathers == good || (good == Good.Wood && building.Type == BuildingType.WoodCamp);

    private static int? Nearest(World world, Ways ways, Cell entrance, List<Cell> places)
    {
        int? best = null;
        foreach (var place in places.OrderBy(place => CostMap.Straight(entrance, place)).Take(Candidates))
        {
            var way = ways.Distance(world, entrance, place);
            best = way == FlowField.NoWay || way >= best ? best : way;
        }
        return best;
    }
}
