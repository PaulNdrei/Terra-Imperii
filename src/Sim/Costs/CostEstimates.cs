using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Forests;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;

namespace Terra.Sim.Costs;

/// <summary>
/// Says how much work a building will cost, before anybody begins it. The pointer, the sites and the computer players ask
/// here. It changes nothing in the world.
/// </summary>
/// <remarks>
/// The numbers come from 1,645 sites in 40 games. <c>bun run measure-rules --costs=20</c> compares them with the truth: do it
/// again after a change of the walks, of the carriers or of the builders.
/// </remarks>
public static class CostEstimates
{
    /// <summary>An average adult works this long in a day: the rest is sleep, food and the walks for them.</summary>
    public const int WorkDay = 3_550;

    /// <summary>To come for one load, to take it and to put it down.</summary>
    private const int Handling = 160;

    /// <summary>In tenths of a tick for the cost of a way: there with free hands, and back with a load.</summary>
    private const int WayAndBack = 17;

    /// <summary>When a good must still be made, carriers bring it from its tree or its rock, and not from the door of the camp.</summary>
    private const int BeyondMaker = 400;

    /// <summary>From so many units on, somebody often comes with the cart. It saves this part of the work, in percent.</summary>
    private const int CartLoad = 8;
    private const int CartSaves = 15;

    /// <summary>An average adult does 100 in a tick. The skill of the builders makes them a little faster.</summary>
    private const int BuildInTick = 115;

    // In tenths of a tick for the cost of the way from home. From very far away, the builders stay longer.
    private const int Coming = 7;
    private const int MostComing = 1_000;

    /// <summary>The builders come again for each delivery, so they walk more when the goods are far. In percent of the work to carry.</summary>
    private const int ComingAgain = 24;

    /// <summary>In a tick, with the time until the tree falls and the walk to the next one.</summary>
    private const int CutInTick = 20;

    /// <summary>The way for a good that nobody in the city has or makes: 80 m of grass.</summary>
    private const int UnknownWay = 400;

    /// <summary>The work for a building that nobody began yet.</summary>
    /// <param name="world">The world.</param>
    /// <param name="ways">The ways of the people.</param>
    /// <param name="plan">The building with its place.</param>
    /// <param name="cells">The other cells that must be free, such as the field of a farm.</param>
    /// <param name="city">The city that builds it.</param>
    public static CostEstimate Of(World world, Ways ways, Building plan, IReadOnlyList<Cell>? cells = null, int city = Ownership.FirstCity)
    {
        var ground = plan.Cells().Concat(cells ?? []).ToHashSet();
        var trees = world.All<Tree>().Where(item => ground.Contains(Cell.Of(world.Get<Position>(item.Entity)))).Select(item => item.Component);
        return new Search(world, ways, city, int.MaxValue).Of(plan.Entrance, plan.Kind.Cost, plan.Kind.Work, trees);
    }

    /// <summary>The work that a site still needs.</summary>
    public static CostEstimate Left(World world, Ways ways, Entity site)
    {
        var building = world.Get<Building>(site);
        var done = world.TryGet<WorkDone>(site, out var work) ? work.Amount : 0;
        var trees = world.All<Felling>().Where(item => item.Component.Site == site.Id && world.Has<Tree>(item.Entity)).Select(item => world.Get<Tree>(item.Entity));
        var missing = building.Kind.Cost.Minus(world.Get<Stock>(site).Held);
        return new Search(world, ways, Ownership.Of(world, site), site.Id).Of(building.Entrance, missing, building.Kind.Work - done, trees);
    }

    /// <summary>One question about one city.</summary>
    /// <param name="world">The world.</param>
    /// <param name="ways">The ways of the people.</param>
    /// <param name="city">The city that builds.</param>
    /// <param name="before">The sites with a lower number are older, so they get their goods first.</param>
    private sealed class Search(World world, Ways ways, int city, int before)
    {
        public CostEstimate Of(Cell entrance, Amounts goods, int work, IEnumerable<Tree> trees)
        {
            var (clear, logs) = (0, 0);
            foreach (var tree in trees)
            {
                (clear, logs) = (clear + Timber.Work(tree), logs + Timber.Logs(tree));
            }
            var carry = Amounts.Empty;
            foreach (var good in GoodKinds.All)
            {
                if (goods[good] > 0)
                {
                    carry = carry.With(good, Carry(entrance, good, goods[good], good == Good.Wood ? logs : 0));
                }
            }
            var build = work <= 0 ? 0 : (work / BuildInTick) + (FromHome(entrance) * Coming / 10) + (carry.Total * ComingAgain / 100);
            return new(carry, build, clear / CutInTick);
        }

        // Carriers take the good from the nearest place, and then from the next one. What the city does not have must still
        // be made. The logs of the trees on the place already lie there.
        private int Carry(Cell entrance, Good good, int units, int here)
        {
            var (ticks, left, promised) = (Loads(good, Math.Min(units, here), 0), Math.Max(0, units - here), Promised(good));
            foreach (var (place, there) in left == 0 ? [] : Places(good).OrderBy(item => CostMap.Straight(entrance, item.Goal) - Work.TaskBoard.Late(world, item.Place)).Select(item => (item.Goal, item.Units)))
            {
                var kept = Math.Min(promised, there);
                promised -= kept;
                var taken = Math.Min(left, there - kept);
                if (taken <= 0 || ways.Distance(world, entrance, place) is var way && way == FlowField.NoWay)
                {
                    continue;
                }
                ticks += Loads(good, taken, way);
                left -= taken;
                if (left == 0)
                {
                    return ticks;
                }
            }
            return ticks + Loads(good, left, (FromMaker(entrance, good) ?? UnknownWay) + BeyondMaker);
        }

        private int Loads(Good good, int units, int way)
        {
            var most = GoodKinds.Of(good).MostInLoad;
            var ticks = (units + most - 1) / most * (Handling + (way * WayAndBack / 10));
            return units >= CartLoad && Ownership.All<Transport.Carrier>(world, city).Count > 0 ? ticks * (100 - CartSaves) / 100 : ticks;
        }

        // Everything that a carrier may take, without what somebody already comes for.
        private List<(Entity Place, Cell Goal, int Units)> Places(Good good)
        {
            Dictionary<int, int> leaving = [];
            foreach (var (_, errand) in Ownership.All<Work.Errand>(world, city))
            {
                if (errand.From != 0 && errand.Good == good)
                {
                    leaving[errand.From] = leaving.GetValueOrDefault(errand.From) + errand.Amount;
                }
            }
            List<(Entity, Cell, int)> places = [];
            void Add(Entity place, int held)
            {
                if (held - leaving.GetValueOrDefault(place.Id) is var units and > 0)
                {
                    places.Add((place, Reach.Goal(world, place), units));
                }
            }
            foreach (var (place, stock) in Ownership.All<Stock>(world, city))
            {
                if (stock.Held[good] > 0 && Storage.Offers(world, place, good))
                {
                    Add(place, stock.Held[good]);
                }
            }
            foreach (var (pile, content) in Ownership.All<Pile>(world, city))
            {
                if (content.Good == good)
                {
                    Add(pile, content.Amount);
                }
            }
            return places;
        }

        // Older sites take their goods first, and before the winter the homes take their logs too.
        private int Promised(Good good)
        {
            var units = Ownership.All<Site>(world, city).Sum(item => item.Entity.Id < before ? Math.Max(0, Storage.Room(world, item.Entity, good)) : 0);
            return units + (GoodKinds.Of(good).Home == HomeUse.Winter ? Pantry.WinterWishes(world, city) : 0);
        }

        private int? FromMaker(Cell entrance, Good good)
        {
            int? best = null;
            foreach (var (place, building) in Ownership.All<Building>(world, city))
            {
                if (Makes(building, good) && Storage.IsReady(world, place)
                    && ways.Distance(world, entrance, building.Entrance) is var way && way != FlowField.NoWay && !(way >= best))
                {
                    best = way;
                }
            }
            return best;
        }

        // The logs come from the trees, so the row of a wood camp names no good.
        private static bool Makes(Building building, Good good) =>
            building.Kind.Recipe?.Out == good || building.Kind.Gathers == good || (good == Good.Wood && building.Type == BuildingType.WoodCamp);

        // The home in the middle stands for all of them. A search for each one would take too long at the pointer.
        private int FromHome(Cell entrance)
        {
            Cell[] homes = [.. Ownership.All<Household>(world, city).Select(item => Reach.Goal(world, item.Entity)).OrderBy(home => CostMap.Straight(entrance, home))];
            return homes.Length == 0 ? 0 : Math.Min(MostComing, ways.Distance(world, entrance, homes[homes.Length / 2]));
        }
    }
}
