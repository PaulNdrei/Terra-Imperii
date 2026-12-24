using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;

namespace Terra.Play.Build;

/// <summary>
/// Where the ground has stone for a quarry. Such ground can be far from the city, so the screen shows the way. The
/// land never changes, so one search is enough for each turn of the building. It runs beside the picture.
/// </summary>
public sealed class QuarryGround
{
    // The full check is slow, so it looks only at this many near places.
    private const int MostChecks = 400;

    // In millimetres.
    private const long Magnet = 7_000;

    private readonly World _world;
    private readonly Task<IReadOnlyList<Building>>[] _places;
    private Task<Building?>? _look;

    public QuarryGround(World world)
    {
        _world = world;
        var land = world.All<Land>()[0].Component;

        // The plans come first, because another thread must not read the world.
        var wishes = Enumerable.Range(0, 4).Select(turn => Culture.Plan(world, BuildingType.Quarry, 0, 0, turn)).ToArray();
        _places = [.. wishes.Select(wish => Task.Run<IReadOnlyList<Building>>(() => Search(land, wish)))];
    }

    /// <summary>Each place where the land itself allows a quarry. Another building can still be in the way.</summary>
    public IReadOnlyList<Building> Places(int turn) => _places[turn].Result;

    /// <summary>The place near the pointer where the quarry fits. The stone is small, so a hand needs some help.</summary>
    public Draft Snap(Position spot, int turn)
    {
        var draft = Draft.At(_world, BuildingType.Quarry, spot, turn);
        if (draft.Fits)
        {
            return draft;
        }
        return Places(turn).Where(place => Apart(place.Middle, spot) < Magnet * Magnet).OrderBy(place => Apart(place.Middle, spot))
            .Select(place => Draft.At(_world, BuildingType.Quarry, place.Middle, turn)).FirstOrDefault(near => near.Fits) ?? draft;
    }

    /// <summary>The place that the last <see cref="Look"/> found, or null.</summary>
    public Building? Nearest => _look is { IsCompletedSuccessfully: true } ? _look.Result : null;

    public bool IsLooking => _look is { IsCompleted: false };

    /// <summary>
    /// Looks for the nearest place where a quarry fits now and where people can walk from here. It takes longer than one
    /// picture, so it works on a copy of the world.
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
        var places = Enumerable.Range(0, 4).SelectMany(Places).OrderBy(place => Apart(place.Middle, from)).Take(MostChecks);
        return places.FirstOrDefault(place => Placement.Check(world, place, Ownership.FirstCity) == Refusal.None && ways.CanReach(world, Cell.Of(from), place.Entrance));
    }

    private static List<Building> Search(Land land, Building wish)
    {
        var isGood = new bool[land.Columns * land.Rows];
        for (var i = 0; i < isGood.Length; i++)
        {
            var center = new Cell(i % land.Columns, i / land.Columns).Center;
            isGood[i] = land.GroundAt(center.X, center.Z) == Ground.Stone && land.StepCost(i % land.Columns, i / land.Columns) > 0;
        }
        List<Building> places = [];
        for (var i = 0; i < isGood.Length; i++)
        {
            var place = wish with { Column = i % land.Columns, Row = i / land.Columns };
            if (isGood[i] && place.Column + place.Columns <= land.Columns && place.Row + place.Rows <= land.Rows
                && place.Cells().All(cell => isGood[(cell.R * land.Columns) + cell.C]) && IsLevel(land, place))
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
