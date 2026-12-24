using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Farming;
using Terra.Sim.Goods;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;

namespace Terra.Sim.Water;

/// <summary>Finds a way for a canal: from the water, never up, along the hill and around houses and fields.</summary>
public static class CanalRoute
{
    // The cost of a cell. A short canal is better than one with no tree in its way.
    private const int Step = 20;
    private const int Tree = 10;
    private const int Road = 40;

    // For each cell away from the straight line, so that the canal goes where the player drew it.
    private const int OffLine = 3;

    /// <summary>A click in the middle of the river means its bank.</summary>
    private const int NearBank = 12;

    /// <summary>How far a canal can go around something, in cells.</summary>
    private const int Detour = 16;

    /// <summary>How far away the river can be from a field, in cells.</summary>
    private const int FarRiver = 80;

    /// <summary>
    /// The canal between two places, or null when there is no way. One of them must be at the river or at a canal, and it
    /// does not matter which one.
    /// </summary>
    public static CellList? Between(World world, Cell from, Cell to)
    {
        var ground = new Ground(world);
        var start = ground.Source(from) ?? ground.Source(to);
        if (start is not { } source)
        {
            return null;
        }
        var goal = ground.Source(from) is null ? from : to;
        // From bank to bank, or a click on the river.
        goal = ground.Source(goal)?.Cell ?? goal;
        var box = Box.Around(source.Cell, goal, Detour);
        // A canal to a field ends beside it.
        Func<Cell, bool> isGoal = ground.FieldAt(goal) is { } field ? cell => Canals.Around(cell).Any(field.Has) : cell => cell == goal;
        return ground.Search([source], isGoal, box, cell => Apart(source.Cell, goal, cell) * OffLine,
            cell => (Math.Abs(goal.C - cell.C) + Math.Abs(goal.R - cell.R)) * Step);
    }

    /// <summary>A canal to a field of the city that is too dry, or null when no field needs one or no way exists.</summary>
    internal static CellList? ToDryField(World world, int city)
    {
        var climate = Climate.Of(world);
        if (climate.UsualSupply(0) >= Climate.Poor)
        {
            return null;
        }
        var ground = new Ground(world);
        foreach (var (_, field) in Ownership.All<Field>(world, city))
        {
            if (climate.UsualSupply(field.Water(world)) < Climate.Poor && ground.ToField(field) is { } way)
            {
                return way;
            }
        }
        return null;
    }

    // The distance to the straight line, in cells.
    private static int Apart(Cell a, Cell b, Cell at)
    {
        long dc = b.C - a.C;
        long dr = b.R - a.R;
        var length = WholeMath.Root((dc * dc) + (dr * dr));
        return length == 0 ? 0 : (int)(Math.Abs((dc * (at.R - a.R)) - (dr * (at.C - a.C))) / length);
    }

    private readonly record struct Box(int West, int North, int East, int South)
    {
        public static Box Around(Cell a, Cell b, int margin) =>
            new(Math.Min(a.C, b.C) - margin, Math.Min(a.R, b.R) - margin, Math.Max(a.C, b.C) + margin, Math.Max(a.R, b.R) + margin);

        public bool Has(Cell cell) => cell.C >= West && cell.R >= North && cell.C <= East && cell.R <= South;
    }

    // What is on the ground now.
    private sealed class Ground
    {
        private readonly Land _land;
        private readonly CellMarks _taken = new([]);
        private readonly CellMarks _trees = new([]);
        private readonly CellMarks _roads = new([]);
        private readonly CellMarks _canals;
        private readonly List<CellMarks> _fields = [];
        private readonly Dictionary<Cell, int> _levels;

        public Ground(World world)
        {
            _land = Placement.TheLand(world);
            _canals = Canals.All(world);
            _levels = Canals.Levels(_land, _canals);
            foreach (var (entity, building) in world.All<Building>())
            {
                if (building.Kind.Open)
                {
                    if (building.Type == BuildingType.Road)
                    {
                        _roads.Add(building.Entrance);
                    }
                    continue;
                }
                _taken.Add(building.Cells());
                _taken.Add(building.Entrance);
                if (world.TryGet<Field>(entity, out var field))
                {
                    _taken.Add(field.Cells);
                    _fields.Add(new(field.Cells));
                }
            }
            _taken.Add(world.All<Pile>().Select(item => Cell.Of(world.Get<Position>(item.Entity))));
            _trees.Add(world.All<Tree>().Select(item => Cell.Of(world.Get<Position>(item.Entity))));
        }

        /// <summary>The nearest cell to this one where a canal can take water, and the height of that water.</summary>
        public (Cell Cell, int Level)? Source(Cell near)
        {
            for (var ring = 0; ring <= (IsRiver(near) ? NearBank : 1); ring++)
            {
                for (var r = -ring; r <= ring; r++)
                {
                    for (var c = -ring; c <= ring; c += Math.Abs(r) == ring ? 1 : Math.Max(1, 2 * ring))
                    {
                        var cell = new Cell(near.C + c, near.R + r);
                        if (LevelAt(cell) is { } level)
                        {
                            return (cell, level);
                        }
                    }
                }
            }
            return null;
        }

        public CellMarks? FieldAt(Cell cell) => _fields.FirstOrDefault(field => field.Has(cell));

        public CellList? ToField(Field field)
        {
            var land = new CellMarks(field.Cells);
            var (first, last) = (new Cell(land.Min(cell => cell.C), land.Min(cell => cell.R)), new Cell(land.Max(cell => cell.C), land.Max(cell => cell.R)));
            var box = Box.Around(first, last, FarRiver);
            List<(Cell, int)> sources = [];
            for (var r = box.North; r <= box.South; r++)
            {
                for (var c = box.West; c <= box.East; c++)
                {
                    if (LevelAt(new(c, r)) is { } level)
                    {
                        sources.Add((new(c, r), level));
                    }
                }
            }
            return Search(sources, cell => Canals.Around(cell).Any(land.Has), box, _ => 0, _ => 0);
        }

        /// <summary>
        /// The cheapest way from a source to a goal. It is null when there is none, or when the whole way is already a canal.
        /// The cheapest way to a cell can go through a dip, and then the water is too low for the hill behind it. So a cell
        /// keeps each way that is cheaper or higher than its other ones.
        /// </summary>
        /// <param name="sources">Where the water comes from, and its height.</param>
        /// <param name="isGoal">The canal can end in this cell.</param>
        /// <param name="box">The search never leaves it.</param>
        /// <param name="extra">An extra cost of a cell.</param>
        /// <param name="left">The least cost from a cell to the goal, so that the search goes there first.</param>
        public CellList? Search(IReadOnlyList<(Cell Cell, int Level)> sources, Func<Cell, bool> isGoal, Box box, Func<Cell, int> extra, Func<Cell, int> left)
        {
            List<(Cell Cell, int Cost, int Level, int Before)> ways = [];
            var best = new Dictionary<Cell, List<int>>();
            var open = new PriorityQueue<int, (int Cost, int Order)>();
            void See(Cell cell, int cost, int from, int before)
            {
                if (!box.Has(cell) || !IsFree(cell) || Canals.LevelIn(_land, cell, from) is not { } level)
                {
                    return;
                }
                cost += _canals.Has(cell) ? 1 : Step + (_trees.Has(cell) ? Tree : 0) + (_roads.Has(cell) ? Road : 0) + extra(cell);
                if (!best.TryGetValue(cell, out var others))
                {
                    best[cell] = others = [];
                }
                foreach (var other in others)
                {
                    if (ways[other].Cost <= cost && ways[other].Level >= level)
                    {
                        return;
                    }
                }
                others.RemoveAll(other => ways[other].Cost >= cost && ways[other].Level <= level);
                others.Add(ways.Count);
                // Of two equal ways, the first one wins on each computer.
                open.Enqueue(ways.Count, (cost + left(cell), ways.Count));
                ways.Add((cell, cost, level, before));
            }
            foreach (var (cell, level) in sources)
            {
                See(cell, 0, level, -1);
            }
            while (open.TryDequeue(out var at, out _))
            {
                var (cell, cost, level, _) = ways[at];
                if (!best[cell].Contains(at))
                {
                    continue;
                }
                if (isGoal(cell))
                {
                    return New(at);
                }
                foreach (var next in Canals.Around(cell))
                {
                    See(next, cost, level, at);
                }
            }
            return null;

            CellList? New(int end)
            {
                List<Cell> way = [];
                for (var at = end; at >= 0; at = ways[at].Before)
                {
                    way.Add(ways[at].Cell);
                }
                way.Reverse();
                // The part in an old canal is not new.
                var cells = way.Skip(way.FindLastIndex(_canals.Has) + 1).ToArray();
                return cells.Length is 0 or > PlaceCanal.MostCells ? null : new(cells);
            }
        }

        private bool IsRiver(Cell cell) => _land.GroundAt(cell.Center.X, cell.Center.Z) == Terrain.Ground.River;

        private int? LevelAt(Cell cell) => !IsFree(cell) ? null
            : _levels.TryGetValue(cell, out var level) ? level
            : Canals.RiverBeside(_land, cell);

        private bool IsFree(Cell cell) => _canals.Has(cell)
            || (!_taken.Has(cell) && Placement.Ground(_land, cell) == Refusal.None && Rise(cell) <= BuildingKinds.Shared(BuildingType.Canal).MostRise);

        private int Rise(Cell cell)
        {
            var (low, high) = _land.HeightRange(cell.C * Land.CellSize, cell.R * Land.CellSize, Land.CellSize, Land.CellSize);
            return high - low;
        }
    }
}
