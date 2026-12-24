using Terra.Sim.Borders;
using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Farming;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Orders;
using Terra.Sim.Paths;
using Terra.Sim.Sight;
using Terra.Sim.Terrain;
using Terra.Sim.Water;
using Terra.Sim.Work;

namespace Terra.Sim.Cities;

/// <summary>
/// Plays a city with the orders of a player: one site at a time, the most urgent need first. It wants to live well and not
/// to win, so it stops to grow at the size of a small town.
/// </summary>
/// <param name="ways">The ways of this world.</param>
/// <param name="leaders">
/// The mayor of each city, or null for a city that a player leads. Without it, a mayor leads each neighbor.
/// </param>
public sealed class MayorSystem(Ways ways, Func<int, Mayor?>? leaders = null) : ISystem
{
    private const int Farthest = 44;
    private const int FarQuarry = 80;
    private const int FieldCells = 80;
    private const int LeastField = 40;

    // Looks for a forest: this many trees stand for all of them.
    private const int Samples = 40;
    private const int FarForest = 75;
    private const int Grove = 10;

    private readonly Territory _territory = new();
    private readonly Woods _woods = new(ways);
    private readonly Func<int, Mayor?> _leaders = leaders ?? (city => city == Ownership.FirstCity ? null : Mayors.Now);

    public void Tick(World world)
    {
        foreach (var city in Ownership.Cities(world))
        {
            if (_leaders(city) is { } mayor && (world.Now + (city * 7L)) % mayor.Interval == 0 && Ownership.HasPeople(world, city))
            {
                MayorAnswers.Give(world, city);
                new Town(world, city, mayor, Cell.Of(Ownership.Middle(world, city)), _territory, _woods).Decide();
            }
        }
    }

    private sealed class Town(World world, int city, Mayor mayor, Cell middle, Territory territory, Woods woods)
    {
        private readonly IReadOnlyList<(Entity Entity, Building Building)> _buildings = Ownership.All<Building>(world, city);
        private readonly PeopleKind _people = Culture.PeopleOf(world, city);

        public void Decide()
        {
            var people = Ownership.All<Needs>(world, city).Count;
            var camps = _buildings.Where(item => item.Building.Type == BuildingType.WoodCamp).ToArray();
            var empty = camps.FirstOrDefault(item => !woods.HasTree(world, item.Entity));
            var live = camps.Count(item => woods.HasTree(world, item.Entity));
            var beds = _buildings.Sum(item => HomeKinds.Of(item.Building.Type)?.Beds ?? 0);
            var isCold = Clock.SeasonOf(world.Now) != Season.Spring && Supply.Spare(world, city, Good.Wood) < Supply.Usual(world, city, Good.Wood) * mayor.LittleWood / 100;
            var isBusy = _buildings.Any(item => !Storage.IsReady(world, item.Entity));
            // Each step is true when it gave an order. A city without wood dies, so a camp never waits for another site.
            _ = ((live == 0 || (isCold && live < 1 + (people / mayor.PeoplePerCamp)) || (!isBusy && live < 2 && Market.Sells(world, city, Good.Wood))) && Camp())
                || isBusy
                || (empty.Building != null && Order(new Demolish(empty.Entity.Id)))
                || (Has(BuildingType.Well) == 0 && Build(BuildingType.Well, 4))
                || (Has(BuildingType.Farm) < 1 + (people / mayor.PeoplePerFarm) + (Market.Sells(world, city, [.. GoodKinds.Foods]) ? 1 : 0) && Farm())
                || (mayor.DigsCanals && CanalRoute.ToDryFields(world, city, IsFree).FirstOrDefault(way => Canals.Check(world, way, city) == Refusal.None) is { } canal && Order(new PlaceCanal(canal)))
                || (Has(BuildingType.Quarry) == 0 && Quarry())
                || Kitchen(people)
                || (Has(BuildingType.Store) < 1 + (people / mayor.PeoplePerStore) && Build(BuildingType.Store, 8))
                || (Has(BuildingType.Well) < 1 + (people / mayor.PeoplePerWell) && Build(BuildingType.Well, 14))
                || (people > mayor.MarketAbove && Has(BuildingType.Market) == 0 && Build(BuildingType.Market, 5))
                || (people > mayor.TempleAbove && Has(BuildingType.Temple) == 0 && Build(BuildingType.Temple, 5))
                || (beds < Math.Min(mayor.MostBeds, people + mayor.SpareBeds) && ((people > mayor.BrickHouseAbove && Build(BuildingType.BrickHouse, 5)) || Build(BuildingType.Hut, 5)));
        }

        private int Has(BuildingType type) => _buildings.Count(item => item.Building.Type == type);

        // From the grain to the meal. One of each step is enough, and the last step grows with the city.
        private bool Kitchen(int people)
        {
            var chain = _people.FoodChain;
            return chain.Where(type => type != BuildingType.Farm)
                .Any(type => Has(type) < (type == chain[^1] ? 1 + (people / mayor.PeoplePerKitchen) : 1) && Build(type, 6));
        }

        private bool Order(Order order)
        {
            OrderSystem.Give(world, order, 0, city);
            return true;
        }

        // A site that waits for goods which the city does not have stops everything else. And a search for the place of a
        // building that the people never make would look at all the land for nothing.
        private bool CanPay(BuildingType type)
        {
            var cost = _people.Of(type).Cost;
            return _people.Builds(type) && Pantry.Wood(world, city) >= cost[Good.Wood] + mayor.WoodReserve
                && GoodKinds.All.All(good => good == Good.Wood || cost[good] == 0 || Pantry.Count(world, city, good) >= cost[good]);
        }

        private bool Build(BuildingType type, int from) => CanPay(type)
            && NearMiddle(type, from) is { } place && Order(new PlaceBuilding(type, place.Column, place.Row, place.Turn));

        private bool Farm()
        {
            // The own bank can have room for the building and no soil for its field. So look at all of it before the other bank.
            return (mayor.MostDetour > 0 && Farm(MiddleWalk)) || Farm(FlowField.NoWay);
        }

        private bool Farm(int farthest)
        {
            for (var from = 12; from < Farthest && CanPay(BuildingType.Farm); from += 8)
            {
                if (Near(BuildingType.Farm, middle, from, Farthest, farthest) is { } place
                    && Farms.Suggest(world, place, FieldCells, city: city) is { Count: >= LeastField } field && field.All(IsFree)
                    && Farms.Check(world, place, field, city) == Refusal.None)
                {
                    return Order(new PlaceFarm(place.Column, place.Row, place.Turn, field));
                }
            }
            return false;
        }

        // The nearest stone that is not on the land of somebody else. Without it, the city must trade.
        private bool Quarry()
        {
            var land = Placement.TheLand(world);
            Building? best = null;
            var nearest = int.MaxValue;
            var quarry = Culture.Plan(world, BuildingType.Quarry, 0, 0, 0, city);
            for (var r = middle.R - FarQuarry; r <= middle.R + FarQuarry; r += 3)
            {
                for (var c = middle.C - FarQuarry; c <= middle.C + FarQuarry; c += 3)
                {
                    var apart = Apart(new(c, r), middle);
                    var place = quarry with { Column = c, Row = r };
                    if (apart < FarQuarry && c >= 0 && r >= 0 && c < land.Columns && r < land.Rows
                        && land.GroundAt(c * Land.CellSize, r * Land.CellSize) == Ground.Stone && LeastWay(place.Entrance, apart) < nearest
                        && IsFree(new(c, r)) && Placement.Check(world, place, city) == Refusal.None && CanWalkTo(place.Entrance)
                        && (mayor.MostDetour == 0 ? 10 * apart : WayHome(place.Entrance)) is var way && way < nearest)
                    {
                        (best, nearest) = (place, way);
                    }
                }
            }
            return best != null && Order(new PlaceBuilding(best.Type, best.Column, best.Row, best.Turn));
        }

        // A fast look before the real way, which is never shorter: no ground is better than a road. The nearest store can
        // stand far from the middle.
        private int LeastWay(Cell from, int apart) => mayor.MostDetour == 0 ? 10 * apart : CostMap.Road * Stores().Min(store => Apart(from, store));

        private bool Camp()
        {
            var found = world.All<Tree>().Select(item => (item.Entity, Cell: Cell.Of(world.Get<Position>(item.Entity))))
                .Where(item => Apart(item.Cell, middle) < FarForest && IsFree(item.Cell)
                    && !Sights.IsUnknown(world, city, item.Cell)).ToArray();
            var trees = found.Select(item => item.Cell).ToArray();
            var best = found.Where((_, i) => i % Math.Max(1, trees.Length / Samples) == 0)
                .Select(item => (item.Cell, Way: Way(item.Entity, item.Cell)))
                .Where(item => item.Way != FlowField.NoWay)
                .Select(item => (item.Cell, item.Way, Score: (item.Way / 10)
                    - (2 * Math.Min(25, trees.Count(other => Math.Abs(other.C - item.Cell.C) < Grove && Math.Abs(other.R - item.Cell.R) < Grove)))
                    + (100 * _buildings.Count(other => other.Building.Type == BuildingType.WoodCamp
                        && Math.Abs(other.Building.Column - item.Cell.C) + Math.Abs(other.Building.Row - item.Cell.R) < 2 * Grove))))
                .OrderBy(item => item.Score).ThenBy(item => item.Cell.R).ThenBy(item => item.Cell.C).Take(3).ToArray();
            // A camp on the other bank is still better than none.
            var place = (mayor.MostDetour == 0 ? null
                    : best.Select(item => Near(BuildingType.WoodCamp, item.Cell, 0, 12, item.Way + mayor.MostDetour)).FirstOrDefault(free => free != null))
                ?? best.Select(item => Near(BuildingType.WoodCamp, item.Cell, 0, 12)).FirstOrDefault(free => free != null);
            return place != null && Order(new PlaceBuilding(place.Type, place.Column, place.Row, place.Turn));
        }

        // What the mayor thinks of the way home.
        // A tree can stand on ground that is too steep to walk on, so the way begins beside it.
        private int Way(Entity tree, Cell at) => mayor.MostDetour == 0 ? 10 * Apart(at, middle) : WayHome(Actions.Reach.Goal(world, tree));

        private static int Apart(Cell a, Cell b) => Math.Max(Math.Abs(a.C - b.C), Math.Abs(a.R - b.R));

        // The walk of a carrier to the nearest store. The straight line crosses a river, and people do not.
        private int WayHome(Cell from) => Stores().Min(store => woods.Way(world, from, store));

        private IEnumerable<Cell> Stores()
        {
            var stores = _buildings.Where(item => Storage.IsStore(world, item.Entity)).Select(item => item.Building.Entrance);
            return stores.DefaultIfEmpty(Home);
        }

        // The longest walk to a store from a place that the mayor calls near.
        private int MiddleWalk => (10 * Farthest) + mayor.MostDetour;

        // A place over the river looks near, so it is only for a city that has no other.
        private Building? NearMiddle(BuildingType type, int from) =>
            (mayor.MostDetour == 0 ? null : Near(type, middle, from, Farthest, MiddleWalk)) ?? Near(type, middle, from, Farthest);

        // The nearest place in growing squares, with a lane of one cell to the next building.
        private Building? Near(BuildingType type, Cell around, int from, int to, int farthest = FlowField.NoWay)
        {
            var plan = Culture.Plan(world, type, 0, 0, 0, city);
            for (var ring = from; ring < to; ring += 2)
            {
                for (var r = -ring; r <= ring; r += 2)
                {
                    var isSide = Math.Abs(r) == ring;
                    for (var c = -ring; c <= ring; c += isSide ? 2 : Math.Max(1, 2 * ring))
                    {
                        // The front looks at the middle.
                        var turn = isSide ? (r < 0 ? 0 : 2) : c < 0 ? 3 : 1;
                        var place = plan with { Column = around.C + c, Row = around.R + r, Turn = turn };
                        if (HasLane(place) && IsFree(Cell.Of(place.Middle)) && Placement.Check(world, place, city) == Refusal.None
                            && CanWalkTo(place.Entrance) && (farthest == FlowField.NoWay || WayHome(place.Entrance) <= farthest))
                        {
                            return place;
                        }
                    }
                }
            }
            return null;
        }

        private bool HasLane(Building place) => _buildings.All(item => item.Building is var other
            && (place.Column > other.Column + other.Columns || other.Column > place.Column + place.Columns
                || place.Row > other.Row + other.Rows || other.Row > place.Row + place.Rows));

        private bool IsFree(Cell cell) => territory.At(world, cell) is not { } holder || holder == city;

        private bool CanWalkTo(Cell cell) => woods.CanWalk(world, Home, cell);

        // A city can lose all its buildings. Then its people begin again in the middle.
        private Cell Home => _buildings.Count > 0 ? _buildings[0].Building.Entrance : middle;
    }
}
