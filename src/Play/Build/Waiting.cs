using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;

namespace Terra.Play.Build;

/// <summary>
/// The orders that wait for the end of a pause, or for the other computers of a shared city. The rules do not know their
/// buildings yet, so a new plan must also look at these.
/// </summary>
public static class Waiting
{
    public static IReadOnlyList<Draft> Drafts(World world) => Drafts(world, Orders(world));

    public static IReadOnlyList<Draft> Drafts(World world, IEnumerable<Order> orders) =>
    [
        .. orders.Select(order => order switch
        {
            PlaceBuilding place => new Draft(Culture.Plan(world, new(place.Type, place.Builders), place.Column, place.Row, place.Turn), new([]), Refusal.None, []),
            PlaceFarm farm => new Draft(Culture.Plan(world, BuildingType.Farm, farm.Column, farm.Row, farm.Turn), farm.Field, Refusal.None, []),
            PlaceBridge bridge => new Draft(Crossings.Plan(world, bridge.Type, bridge.From, bridge.Turn), new([]), Refusal.None, []),
            PlaceRoad road => new Draft(Culture.Plan(world, BuildingType.Road, road.Cells[0].C, road.Cells[0].R, 0), road.Cells, Refusal.None, []),
            _ => null,
        }).OfType<Draft>(),
    ];

    /// <summary>The buildings that the player already wants to demolish.</summary>
    public static IReadOnlySet<int> Demolitions(World world) => Demolitions(Orders(world));

    public static IReadOnlySet<int> Demolitions(IEnumerable<Order> orders) =>
        orders.OfType<Demolish>().Select(order => order.Building).ToHashSet();

    /// <summary>The same plan, but it does not fit when it needs the ground of a waiting one.</summary>
    public static Draft Among(this Draft draft, IReadOnlyList<Draft> waiting)
    {
        if (!draft.Fits || waiting.Count == 0)
        {
            return draft;
        }
        var (taken, doors) = (waiting.SelectMany(Ground).ToHashSet(), waiting.Where(HasDoor).Select(other => other.Building.Entrance).ToHashSet());
        if (draft.Building.Type == BuildingType.Road)
        {
            // Two roads can cross. A road can also go to a door.
            Cell[] bad = [.. draft.Bad.Union(draft.Cells.Where(taken.Contains))];
            return draft with { Bad = bad, Reason = bad.Length == draft.Cells.Count ? Refusal.SomethingInTheWay : Refusal.None };
        }
        var ground = Ground(draft).ToHashSet();
        return ground.Overlaps(taken) || taken.Contains(draft.Building.Entrance) && !IsRoad(waiting, draft.Building.Entrance)
            ? draft with { Reason = Refusal.SomethingInTheWay }
            : ground.Overlaps(doors) ? draft with { Reason = Refusal.BlocksAnEntrance } : draft;
    }

    private static bool HasDoor(Draft draft) => !draft.Building.Kind.Open;

    private static bool IsRoad(IReadOnlyList<Draft> waiting, Cell cell) =>
        waiting.Any(other => other.Building.Type == BuildingType.Road && other.Cells.Contains(cell));

    private static IEnumerable<Cell> Ground(Draft draft) =>
        draft.Building.Type == BuildingType.Road ? draft.Cells : draft.Building.Cells().Concat(draft.Cells);

    /// <summary>The orders of our city that are in the world. The mayor of a neighbor uses the same orders.</summary>
    public static IEnumerable<Order> Orders(World world) => world.All<PendingOrder>()
        .Where(item => item.Component.City == Ownership.FirstCity).Select(item => item.Component.Order);
}
