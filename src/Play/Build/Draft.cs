using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Farming;
using Terra.Sim.Orders;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;

namespace Terra.Play.Build;

/// <summary>What the pointer holds before the player builds it: the place, the reason why it does not fit, and the order.</summary>
/// <param name="Building">The building, or the first cell of a road.</param>
/// <param name="Cells">The field of a farm, or the cells of a road. Else it is empty.</param>
/// <param name="Reason">None when it fits.</param>
/// <param name="Bad">The cells of a road that do not fit. The road leaves them out.</param>
public sealed record Draft(Building Building, CellList Cells, Refusal Reason, IReadOnlyList<Cell> Bad)
{
    // A field without a drag has this size, and a longer drag gives more.
    private const int UsualField = 40;
    private const int LeastField = 16;

    public bool Fits => Reason == Refusal.None;

    /// <summary>The trees that people must cut first.</summary>
    public int Trees(World world)
    {
        var cells = Building.Cells().Concat(Cells).ToHashSet();
        return world.All<Tree>().Count(item => cells.Contains(Cell.Of(world.Get<Position>(item.Entity))));
    }

    /// <summary>The number of sites, for the price.</summary>
    public int Copies => Building.Type == BuildingType.Road ? Cells.Count - Bad.Count : 1;

    public Order Order => Building.Type switch
    {
        BuildingType.Road => new PlaceRoad(Cells),
        _ when Building.Kind.Deck is not null => new PlaceBridge(Building.Type, Building.Entrance, Building.Turn),
        BuildingType.Farm => new PlaceFarm(Building.Column, Building.Row, Building.Turn, Cells),
        _ => new PlaceBuilding(Building.Type, Building.Column, Building.Row, Building.Turn, Building.Builders),
    };

    /// <summary>A building with its middle at the pointer.</summary>
    public static Draft At(World world, Design design, Position spot, int turn)
    {
        var building = Centered(world, design, spot, turn);
        return design.Type switch
        {
            BuildingType.Road => Road(world, Cell.Of(spot), Cell.Of(spot)),
            BuildingType.Farm => WithField(world, building, Farms.Suggest(world, building, UsualField)),
            _ => new(building, new([]), Placement.Check(world, building, Ownership.FirstCity), []),
        };
    }

    /// <summary>
    /// The bridge from one bank to the other one. The builders begin on a bank that the people can reach, so the way of the
    /// drag does not matter.
    /// </summary>
    /// <param name="world">The world.</param>
    /// <param name="type">A building with a deck.</param>
    /// <param name="from">The start of the drag, or the cell of the pointer.</param>
    /// <param name="to">The end of the drag, or null to find the shortest bridge at the pointer.</param>
    /// <param name="ways">The ways of the people.</param>
    public static Draft Bridge(World world, BuildingType type, Cell from, Cell? to, Ways ways)
    {
        // The number of a turn is the side of the front, and a bridge goes away from its front.
        int[] turns = to is not { } goal || goal == from ? [0, 1, 2, 3]
            : Math.Abs(goal.C - from.C) > Math.Abs(goal.R - from.R) ? [goal.C > from.C ? 1 : 3]
            : [goal.R > from.R ? 2 : 0];
        var people = Ownership.All<Citizen>(world, Ownership.FirstCity).Select(item => Cell.Of(world.Get<Position>(item.Entity))).DefaultIfEmpty(Cell.Of(world.All<Land>()[0].Component.Start)).First();
        return turns.Select(turn => Crossings.Plan(world, type, from, turn))
            .SelectMany(plan => (Building[])[plan, plan with { Turn = (plan.Turn + 2) % 4 }])
            .Select(plan => new Draft(plan, new([]), Placement.Check(world, plan, Ownership.FirstCity), []))
            .OrderByDescending(draft => draft.Fits)
            .ThenBy(draft => draft.Reason == Refusal.NothingToCross)
            .ThenByDescending(draft => ways.CanReach(world, people, draft.Building.Entrance))
            .ThenBy(draft => draft.Building.Length)
            .First();
    }

    /// <summary>A farm at the start of the drag. Its front turns to the pointer, and its field grows that way.</summary>
    public static Draft Farm(World world, Position start, Position spot)
    {
        var (east, south) = (spot.X - start.X, spot.Z - start.Z);
        var turn = Math.Abs(east) > Math.Abs(south) ? (east > 0 ? 3 : 1) : south > 0 ? 0 : 2;
        var building = Centered(world, BuildingType.Farm, start, turn);
        var goal = Cell.Of(spot);
        var length = Math.Max(Math.Abs(goal.C - building.Entrance.C), Math.Abs(goal.R - building.Entrance.R));
        var count = Math.Clamp(length * 7, LeastField, Farms.MostCells);
        return WithField(world, building, Farms.Suggest(world, building, count, goal));
    }

    /// <summary>A road from one cell to another one, in small steps, so that there is no gap at a corner.</summary>
    public static Draft Road(World world, Cell from, Cell to)
    {
        List<Cell> cells = [from];
        var at = from;
        while (at != to)
        {
            // The next step is the one that stays nearest to the straight line.
            var (dc, dr) = (to.C - at.C, to.R - at.R);
            var stepC = at with { C = at.C + Math.Sign(dc) };
            var stepR = at with { R = at.R + Math.Sign(dr) };
            at = dr == 0 || (dc != 0 && OffLine(from, to, stepC) <= OffLine(from, to, stepR)) ? stepC : stepR;
            cells.Add(at);
        }
        var checks = cells.Select(cell => (cell, Reason: Placement.Check(world, Culture.Plan(world, BuildingType.Road, cell.C, cell.R, 0), Ownership.FirstCity))).ToArray();
        var bad = checks.Where(check => check.Reason != Refusal.None).ToArray();
        return new(
            Culture.Plan(world, BuildingType.Road, from.C, from.R, 0),
            new(cells),
            bad.Length == cells.Count ? bad[0].Reason : Refusal.None,
            [.. bad.Select(check => check.cell)]);
    }

    private static Draft WithField(World world, Building farm, CellList field)
    {
        var place = Placement.Check(world, farm, Ownership.FirstCity);
        var reason = place != Refusal.None ? place : field.Count < LeastField ? Refusal.NotFertile : Farms.Check(world, farm, field, Ownership.FirstCity);
        if (reason is Refusal.NotFertile or Refusal.FieldInParts && Farms.EndsAtTheUnknown(world, farm, field))
        {
            reason = Refusal.NotSeen;
        }
        return new(farm, field, reason, []);
    }

    private static long OffLine(Cell from, Cell to, Cell at) =>
        Math.Abs(((long)(to.C - from.C) * (at.R - from.R)) - ((long)(to.R - from.R) * (at.C - from.C)));

    private static Building Centered(World world, Design design, Position spot, int turn)
    {
        var shape = Culture.Plan(world, design, 0, 0, turn);
        int First(int at, int cells) => (int)Math.Round((at / (double)Land.CellSize) - (cells / 2.0));
        return shape with { Column = First(spot.X, shape.Columns), Row = First(spot.Z, shape.Rows) };
    }
}
