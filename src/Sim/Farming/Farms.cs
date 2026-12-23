using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Terrain;

namespace Terra.Sim.Farming;

/// <summary>Where a field can be, and a good shape for it.</summary>
public static class Farms
{
    public const int MostCells = 120;
    private const int LeastFertility = 15;
    private const int Farthest = 16;

    /// <summary>Checks the building of the farm and each cell of its field.</summary>
    public static Refusal Check(World world, Building farm, CellList cells)
    {
        var place = Placement.Check(world, farm);
        if (place != Refusal.None)
        {
            return place;
        }
        if (cells.Count is 0 or > MostCells)
        {
            return Refusal.TooLarge;
        }
        var taken = Taken(world, farm);
        var land = Placement.TheLand(world);
        foreach (var cell in cells)
        {
            var problem = CellProblem(land, farm, taken, cell);
            if (problem != Refusal.None)
            {
                return problem;
            }
        }
        var all = new Dictionary<Cell, bool>();
        foreach (var cell in cells)
        {
            all[cell] = false;
        }
        return all.Count != cells.Count || !Connected(all, cells[0])
            ? Refusal.FieldInParts
            : Placement.Things(world, all.ContainsKey);
    }

    /// <summary>
    /// A field that follows the land: it grows from the farm, cell after cell, and takes the most fertile one first.
    /// It gives fewer cells when there is no more room.
    /// </summary>
    public static CellList Suggest(World world, Building farm, int count)
    {
        var land = Placement.TheLand(world);
        var taken = Taken(world, farm);
        foreach (var (entity, _) in world.All<Tree>())
        {
            taken[Cell.Of(world.Get<Position>(entity))] = true;
        }
        foreach (var (entity, _) in world.All<Goods.Pile>())
        {
            taken[Cell.Of(world.Get<Position>(entity))] = true;
        }
        var open = new PriorityQueue<Cell, long>();
        var order = 0;
        void See(Cell cell)
        {
            if (CellProblem(land, farm, taken, cell) != Refusal.None)
            {
                return;
            }
            taken[cell] = true;
            // Close to the farm counts more than a little fertility, so that the field stays compact.
            var (dc, dr) = (cell.C - farm.Entrance.C, cell.R - farm.Entrance.R);
            long score = (dc * dc) + (dr * dr) - land.FertilityAt(cell.Center.X, cell.Center.Z);
            open.Enqueue(cell, (score * 100_000) + order++);
        }
        List<Cell> cells = [];
        foreach (var cell in Around(farm.Entrance))
        {
            See(cell);
        }
        while (cells.Count < Math.Min(count, MostCells) && open.TryDequeue(out var next, out _))
        {
            cells.Add(next);
            foreach (var cell in Around(next))
            {
                See(cell);
            }
        }
        return new(cells);
    }

    internal static void AddField(World world, Entity farm, CellList cells)
    {
        var land = Placement.TheLand(world);
        var first = 0;
        foreach (var cell in cells)
        {
            var entity = world.Create();
            first = first == 0 ? entity.Id : first;
            var at = cell.Center;
            world.Set(entity, at);
            world.Set(entity, new Plot(farm.Id, land.FertilityAt(at.X, at.Z), -1));
        }
        world.Set(farm, new Field(cells, first));
        if (world.Has<Site>(farm))
        {
            Construction.MarkTrees(world, farm, cells.Contains);
        }
    }

    private static Refusal CellProblem(Land land, Building farm, Dictionary<Cell, bool> taken, Cell cell)
    {
        var ground = Placement.Ground(land, cell);
        if (ground != Refusal.None)
        {
            return ground;
        }
        if (taken.ContainsKey(cell))
        {
            return Refusal.SomethingInTheWay;
        }
        if (Math.Max(Math.Abs(cell.C - farm.Entrance.C), Math.Abs(cell.R - farm.Entrance.R)) > Farthest)
        {
            return Refusal.TooFarFromTheFarm;
        }
        return land.FertilityAt(cell.Center.X, cell.Center.Z) < LeastFertility ? Refusal.NotFertile : Refusal.None;
    }

    // Each cell that a building, an entrance or a field uses.
    private static Dictionary<Cell, bool> Taken(World world, Building farm)
    {
        var taken = new Dictionary<Cell, bool>();
        void Add(Building building)
        {
            foreach (var cell in building.Cells())
            {
                taken[cell] = true;
            }
            taken[building.Entrance] = true;
        }
        Add(farm);
        foreach (var (entity, building) in world.All<Building>())
        {
            Add(building);
            if (world.TryGet<Field>(entity, out var field))
            {
                foreach (var cell in field.Cells)
                {
                    taken[cell] = true;
                }
            }
        }
        return taken;
    }

    private static bool Connected(Dictionary<Cell, bool> cells, Cell first)
    {
        var open = new Stack<Cell>([first]);
        var seen = 0;
        while (open.TryPop(out var cell))
        {
            if (!cells.TryGetValue(cell, out var done) || done)
            {
                continue;
            }
            cells[cell] = true;
            seen++;
            foreach (var next in Around(cell))
            {
                open.Push(next);
            }
        }
        return seen == cells.Count;
    }

    private static Cell[] Around(Cell cell) =>
        [new(cell.C, cell.R + 1), new(cell.C - 1, cell.R), new(cell.C, cell.R - 1), new(cell.C + 1, cell.R)];
}
