using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Deposits;
using Terra.Sim.Goods;
using Terra.Sim.Paths;
using Terra.Sim.Sight;
using Terra.Sim.Terrain;

namespace Terra.Play.Build;

/// <summary>A cell where the building fits, with how rich it is.</summary>
public readonly record struct RichCell(Cell Cell, int Richness);

/// <summary>
/// Where the ground has something for a building that digs, such as stone for a quarry. Such ground can be far from the
/// city, so the screen shows the way. The form of the zones never changes, so one search is enough for each turn of the
/// building. It runs beside the picture.
/// </summary>
public sealed class DigGround
{
    // The full check is slow, so it looks only at this many near places of each zone.
    private const int MostChecks = 400;

    // In millimetres.
    private const long Magnet = 7_000;

    private readonly World _world;
    private readonly BuildingType _type;
    private readonly Task<IReadOnlyList<Building>>[] _places;
    private Task<Building?>? _look;

    public DigGround(World world, BuildingType type = BuildingType.Quarry)
    {
        (_world, _type) = (world, type);
        var land = world.All<Land>()[0].Component;

        // The plans and the zones come first, because another thread must not read the world.
        var wishes = Enumerable.Range(0, 4).Select(turn => Culture.Plan(world, type, 0, 0, turn)).ToArray();
        var good = wishes[0].Kind.Digs;
        var zones = world.All<Deposit>().Where(item => item.Component.Good == good).Select(item => item.Component.Zone).ToHashSet();
        var ground = Task.Run(() => GroundOf(land, good, zones));
        _places = [.. wishes.Select(wish => Task.Run<IReadOnlyList<Building>>(async () => Search(land, await ground, wish)))];
    }

    /// <summary>The people of the player have such a building, and it stands only on ground with a material.</summary>
    public static bool Needs(World world, BuildingType type) =>
        Culture.PeopleOf(world) is var people && people.Builds(type) && people.Of(type).Digs != Good.None;

    /// <summary>Each place where the land itself allows the building. Another building can still be in the way.</summary>
    public IReadOnlyList<Building> Places(int turn) => _places[turn].Result;

    /// <summary>The cells of all places that the city knows and that are not empty, for the color of the ground.</summary>
    public IReadOnlyList<RichCell> Shining()
    {
        var land = _world.All<Land>()[0].Component;
        var empty = Empty(_world);
        var knowsAll = Vision.Of(_world).IsMapKnown;
        return [.. Enumerable.Range(0, 4).SelectMany(Places).SelectMany(place => place.Cells()).Distinct()
            .Where(cell => !empty.Contains(land.ZoneAt(cell.Center.X, cell.Center.Z))
                && (knowsAll || Sights.Of(_world, Ownership.FirstCity, cell.Center) != View.Unknown))
            .Select(cell => new RichCell(cell, land.RichnessAt(cell.Center.X, cell.Center.Z)))];
    }

    /// <summary>The place near the pointer where the building fits. The ground is small, so a hand needs some help.</summary>
    public Draft Snap(Position spot, int turn)
    {
        var draft = Draft.At(_world, _type, spot, turn);
        if (draft.Fits)
        {
            return draft;
        }
        return Places(turn).Where(place => Apart(place.Middle, spot) < Magnet * Magnet).OrderBy(place => Apart(place.Middle, spot))
            .Select(place => Draft.At(_world, _type, place.Middle, turn)).FirstOrDefault(near => near.Fits) ?? draft;
    }

    /// <summary>The place that the last <see cref="Look"/> found, or null.</summary>
    public Building? Nearest => _look is { IsCompletedSuccessfully: true } ? _look.Result : null;

    public bool IsLooking => _look is { IsCompleted: false };

    /// <summary>
    /// Looks for the nearest place where the building fits now and where people can walk from here. A zone near its end
    /// comes after all others. It takes longer than one picture, so it works on a copy of the world.
    /// </summary>
    public Task Look(Position from)
    {
        if (!IsLooking)
        {
            var copy = _world.Copy([]);
            _look = Task.Run(() => Find(copy, from));
        }
        return _look!;
    }

    private Building? Find(World world, Position from)
    {
        var ways = new Ways();
        var land = world.All<Land>()[0].Component;
        var empty = Empty(world);
        var low = world.All<Deposit>().Where(item => item.Component.IsLow).Select(item => item.Component.Zone).ToHashSet();
        return Enumerable.Range(0, 4).SelectMany(Places).GroupBy(place => land.ZoneAt(place.Middle.X, place.Middle.Z))
            .Where(zone => !empty.Contains(zone.Key))
            .Select(zone => (IsLow: low.Contains(zone.Key), Places: zone.OrderBy(place => Apart(place.Middle, from)).ToArray()))
            .OrderBy(zone => zone.IsLow).ThenBy(zone => Apart(zone.Places[0].Middle, from))
            .SelectMany(zone => zone.Places.Take(MostChecks))
            .FirstOrDefault(place => Placement.Check(world, place, Ownership.FirstCity) == Refusal.None && ways.CanReach(world, Cell.Of(from), place.Entrance));
    }

    private static HashSet<int> Empty(World world) =>
        [.. world.All<Deposit>().Where(item => item.Component.Left == 0).Select(item => item.Component.Zone)];

    // For each cell, 0 where nobody can dig, or the number of the zone plus 1. A land with no zones is one zone.
    private static int[] GroundOf(Land land, Good good, HashSet<int> zones)
    {
        var ground = new int[land.Columns * land.Rows];
        for (var i = 0; i < ground.Length; i++)
        {
            var (column, row) = (i % land.Columns, i / land.Columns);
            var center = new Cell(column, row).Center;
            var zone = land.ZoneAt(center.X, center.Z);
            var hasIt = land.HasZones ? zones.Contains(zone) : good == Good.Stone && land.GroundAt(center.X, center.Z) == Ground.Stone;
            ground[i] = hasIt && land.StepCost(column, row) > 0 ? zone + 1 : 0;
        }
        return ground;
    }

    private static List<Building> Search(Land land, int[] ground, Building wish)
    {
        List<Building> places = [];
        for (var i = 0; i < ground.Length; i++)
        {
            var place = wish with { Column = i % land.Columns, Row = i / land.Columns };
            if (ground[i] > 0 && place.Column + place.Columns <= land.Columns && place.Row + place.Rows <= land.Rows
                && place.Cells().All(cell => ground[(cell.R * land.Columns) + cell.C] == ground[i]) && IsLevel(land, place))
            {
                places.Add(place);
            }
        }
        return places;
    }

    private static bool IsLevel(Land land, Building place)
    {
        var (low, high) = land.HeightRange(
            place.Column * Land.CellSize, place.Row * Land.CellSize, place.Columns * Land.CellSize, place.Rows * Land.CellSize);
        return high - low <= place.Kind.MostRise && land.StepCost(place.Entrance.C, place.Entrance.R) > 0;
    }

    private static long Apart(Position a, Position b) => ((long)(a.X - b.X) * (a.X - b.X)) + ((long)(a.Z - b.Z) * (a.Z - b.Z));
}
