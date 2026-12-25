using Terra.Sim.Borders;
using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Farming;
using Terra.Sim.Orders;
using Terra.Sim.Paths;
using Terra.Sim.Sight;
using Terra.Sim.Terrain;
using Terra.Sim.Trails;
using Terra.Sim.Work;

namespace Terra.Sim.Cities.Planning;

/// <summary>
/// Finds the place of a building. It compares some places that are allowed, and takes the one with the shortest walks.
/// Lengths are cells, and 10 is one cell of flat grass where the real way counts.
/// </summary>
internal sealed class Places(World world, int city, Prospect prospect, Ways ways, Woods woods, Territory territory, Surveyor surveyor)
{
    private const int Farthest = 44;
    private const int NearStone = 80;

    // Most starts have no stone near. A village has no hands for such long walks, but a town with no stone builds no school.
    private const int FarStone = 160;
    private const int TownPeople = 30;
    private const int FarForest = 75;
    private const int FieldCells = 80;
    private const int LeastField = 40;

    /// <summary>A home in this distance from its well has near water. A little less than 60 metres, because no way is straight.</summary>
    private const int NearWell = 22;

    /// <summary>So many allowed places compete. More take more time and are hardly better.</summary>
    private const int Compared = 24;
    private const int ComparedFields = 3;

    // So many trees stand for the whole forest.
    private const int Samples = 40;
    private const int Grove = 10;
    private const int DenseGrove = 25;

    /// <summary>A house in a row with its neighbor looks planned. It is worth a walk of so many cells.</summary>
    private const int InARow = 8;

    /// <summary>The wear of a path that a new building should not close.</summary>
    private const int Worn = 250;
    private const int OnAPath = 12;

    private readonly Cell _middle = Cell.Of(Ownership.Middle(world, city));
    // The goods go to the store, and the middle of a city can lie under a house.
    private readonly Cell _door = prospect.Buildings.OrderBy(item => Storage.IsStore(world, item.Entity) ? 0 : 1)
        .Select(item => (Cell?)item.Building.Entrance).FirstOrDefault() ?? Cell.Of(Ownership.Middle(world, city));
    private readonly WornGround _worn = WornGround.Of(world);

    /// <summary>The best place that the city knows and the order that builds there, or null when it fits nowhere.</summary>
    public (Building Place, Order Order)? Find(Want want, BuildingType type) => want switch
    {
        Want.Field => Field(),
        Want.Wood => Order(Camp()),
        Want.Beds => Order(Best(type, _middle, 5, HomeWalk)),
        Want.Water => Order(Best(type, _middle, 4, place => WaterWalk(place) + (Apart(place.Entrance, _middle) / 2))),
        _ when Culture.PeopleOf(world, city).Of(type).OnStone => Order(Stone(type)),
        _ => Order(Best(type, _middle, 5, place => Apart(place.Entrance, _middle) + Row(place))),
    };

    private static (Building, Order)? Order(Building? place) =>
        place is null ? null : (place, new PlaceBuilding(place.Type, place.Column, place.Row, place.Turn));

    // People drink and eat each day, so the way to the well counts most. Near water is near enough.
    private int HomeWalk(Building place) =>
        (2 * Math.Max(NearWell, Wells().Select(well => Apart(place.Entrance, well)).DefaultIfEmpty(0).Min()))
        + Apart(place.Entrance, _middle) + Row(place);

    // The mean walk of all homes when the new well is here too.
    private int WaterWalk(Building place)
    {
        var homes = prospect.Buildings.Where(item => Homes.HomeKinds.Of(item.Building.Type) != null).Select(item => item.Building.Entrance).ToArray();
        Cell[] wells = [.. Wells(), place.Entrance];
        return homes.Length == 0 ? 0 : homes.Sum(home => Math.Max(NearWell, wells.Min(well => Apart(home, well)))) / homes.Length;
    }

    private IEnumerable<Cell> Wells() => prospect.Buildings.Where(item => item.Building.Type == BuildingType.Well).Select(item => item.Building.Entrance);

    // Less than zero in a street, and more on a path that people use.
    private int Row(Building place) =>
        (prospect.Buildings.Any(item => item.Building is { Kind.Open: false } other && other.Turn == place.Turn && (place.Turn % 2 == 0
            ? other.Entrance.R == place.Entrance.R && Gap(place.Column, place.Columns, other.Column, other.Columns) <= 2
            : other.Entrance.C == place.Entrance.C && Gap(place.Row, place.Rows, other.Row, other.Rows) <= 2)) ? -InARow : 0)
        + (place.Cells().Any(cell => _worn.At(cell) >= Worn) ? OnAPath : 0);

    private static int Gap(int a, int lengthOfA, int b, int lengthOfB) => Math.Max(b - (a + lengthOfA), a - (b + lengthOfB));

    private Building? Best(BuildingType type, Cell around, int from, Func<Building, int> walk) =>
        Near(type, around, from, Farthest).Take(Compared).Select(place => (Place: place, Walk: walk(place)))
            .OrderBy(item => item.Walk).ThenBy(item => item.Place.Row).ThenBy(item => item.Place.Column).FirstOrDefault().Place;

    // A good soil grows faster, so it is worth some steps.
    private (Building, Order)? Field()
    {
        var land = Placement.TheLand(world);
        List<(Building Place, PlaceFarm Order, int Value)> fields = [];
        for (var from = 12; from < Farthest && fields.Count < ComparedFields; from += 8)
        {
            if (Near(BuildingType.Farm, _middle, from, Farthest).FirstOrDefault() is { } place
                && Farms.Suggest(world, place, FieldCells, city: city, asKnown: true) is { Count: >= LeastField } field && field.All(IsFree)
                && Farms.Check(world, place, field, city, true) == Refusal.None)
            {
                fields.Add((place, new(place.Column, place.Row, place.Turn, field),
                    (field.Sum(cell => land.FertilityAt(cell.Center.X, cell.Center.Z)) / FieldCells) - Apart(place.Entrance, _middle)));
            }
        }
        return fields.Count == 0 ? null : fields.OrderByDescending(item => item.Value).Select(item => (item.Place, item.Order)).First();
    }

    // The nearest stone that is not on the land of somebody else. Without it, the city must trade.
    private Building? Stone(BuildingType type)
    {
        var land = Placement.TheLand(world);
        var quarry = Culture.Plan(world, type, 0, 0, 0, city);
        Building? best = null;
        var least = int.MaxValue;
        var far = prospect.People < TownPeople ? NearStone : FarStone;
        for (var r = Math.Max(0, _middle.R - far); r < Math.Min(land.Rows, _middle.R + far); r += 3)
        {
            for (var c = Math.Max(0, _middle.C - far); c < Math.Min(land.Columns, _middle.C + far); c += 3)
            {
                var place = quarry with { Column = c, Row = r };
                if (Apart(new(c, r), _middle) * CostMap.Flat < least && land.GroundAt(c * Land.CellSize, r * Land.CellSize) == Ground.Stone
                    && Fits(place) && ways.Distance(world, place.Entrance, _door) is var walk && walk < least)
                {
                    (best, least) = (place, walk);
                }
            }
        }
        return best;
    }

    // A dense forest with a short way home, and not the forest of the last camp.
    private Building? Camp()
    {
        var trees = world.All<Tree>().Select(item => Cell.Of(world.Get<Position>(item.Entity)))
            .Where(cell => Apart(cell, _middle) < FarForest && IsFree(cell) && !Sights.IsUnknown(world, city, cell)).ToArray();
        return trees.Where((_, i) => i % Math.Max(1, trees.Length / Samples) == 0)
            .Select(cell => (Cell: cell, Walk: ways.Distance(world, cell, _door)))
            .Where(item => item.Walk != FlowField.NoWay)
            .OrderBy(item => (item.Walk / CostMap.Flat)
                - (2 * Math.Min(DenseGrove, trees.Count(other => Apart(other, item.Cell) < Grove)))
                + (100 * prospect.Camps.Count(camp => Apart(camp.Building.Entrance, item.Cell) < Grove)))
            .ThenBy(item => item.Cell.R).ThenBy(item => item.Cell.C).Take(3)
            .Select(item => Near(BuildingType.WoodCamp, item.Cell, 0, 12).FirstOrDefault()).FirstOrDefault(place => place != null);
    }

    // The allowed places in growing squares. The front looks at the middle of them.
    private IEnumerable<Building> Near(BuildingType type, Cell around, int from, int to)
    {
        var plan = Culture.Plan(world, type, 0, 0, 0, city);
        for (var ring = from; ring < to; ring += 2)
        {
            for (var r = -ring; r <= ring; r += 2)
            {
                var isSide = Math.Abs(r) == ring;
                for (var c = -ring; c <= ring; c += isSide ? 2 : Math.Max(1, 2 * ring))
                {
                    var place = plan with { Column = around.C + c, Row = around.R + r, Turn = isSide ? (r < 0 ? 0 : 2) : c < 0 ? 3 : 1 };
                    if (HasLane(place) && Fits(place))
                    {
                        yield return place;
                    }
                }
            }
        }
    }

    private bool Fits(Building place) => IsFree(Cell.Of(place.Middle)) && !surveyor.IsRefused(place) && Placement.Check(world, place, city, asKnown: true) == Refusal.None
        && woods.CanWalk(world, _door, place.Entrance);

    // One free cell on each side, so that nobody walks around a long wall of houses.
    private bool HasLane(Building place) => prospect.Buildings.All(item => item.Building is var other && (other.Kind.Open
        || Gap(place.Column, place.Columns, other.Column, other.Columns) > 0 || Gap(place.Row, place.Rows, other.Row, other.Rows) > 0));

    /// <summary>The land of nobody else.</summary>
    public bool IsFree(Cell cell) => territory.At(world, cell) is not { } holder || holder == city;

    private static int Apart(Cell a, Cell b) => Math.Max(Math.Abs(a.C - b.C), Math.Abs(a.R - b.R));
}
