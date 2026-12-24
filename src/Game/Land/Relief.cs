using Godot;
using Terra.Play.Maps;
using SimLand = Terra.Sim.Terrain.Land;

namespace Terra.Game.Land;

/// <summary>
/// The shape of the land in metres, and of the country around it. The rules end at the edge of the map. The eye must
/// not see an edge, so this class continues the coast and the river, and adds hills that rise to far mountains.
/// </summary>
internal sealed class Relief
{
    /// <summary>The distance between two corners.</summary>
    public const float Cell = SimLand.CellSize / 1000f;

    /// <summary>The corners around the map on each side that the textures and the small details cover.</summary>
    public const int Border = 320;

    /// <summary>The depth at a corner with no water near it.</summary>
    public const float Dry = -4f;

    // Metres around a ford with no reeds and no small stones, so that each person sees and reaches it.
    private const float FordRoom = 7;

    // The rules let people walk through 0.3 m of water. That is only the foot of an adult, and a long tunic hides it. So the
    // eye gets a deeper bed, up to the knee. The rules do not know it.
    private const float RulesDepth = 0.3f;
    private const float WadingDepth = 0.44f;
    private const float Slope = 6;
    private const float MostBend = 5;

    private readonly SimLand _land;
    private readonly float[] _height;
    private readonly float[] _depth;
    private readonly float[] _toWater;
    private readonly Vector2 _horizon;
    private readonly Lazy<List<RiverStone>> _stones;

    // Each picture asks for many heights, so these stay and no call makes a new object.
    private readonly Func<int, int, float> _heightOf;
    private readonly Func<int, int, float> _depthOf;

    public Relief(SimLand land)
    {
        _land = land;
        (_heightOf, _depthOf) = (Height, Depth);
        Size = land.Columns + (2 * Border);
        Fords = Terra.Play.Maps.Fords.Of(land);
        _toWater = DistanceToWater(land);
        _horizon = HorizonOf(land);
        _height = new float[Size * Size];
        _depth = new float[Size * Size];
        _stones = new(() => RiverStones.Find(this));
        Parallel.For(0, Size, row =>
        {
            for (var column = 0; column < Size; column++)
            {
                (_height[(row * Size) + column], _depth[(row * Size) + column]) = Shape(column - Border, row - Border);
            }
        });
    }

    /// <summary>The number of corners on each side of the area that the textures cover.</summary>
    public int Size { get; }

    /// <summary>The length of the map in metres.</summary>
    public float MapSize => _land.Columns * Cell;

    public SimLand Land => _land;

    /// <summary>The low places of the river, where people cross.</summary>
    public IReadOnlyList<Ford> Fords { get; }

    /// <summary>The place is in a ford, or this near to it.</summary>
    public bool IsInFord(float x, float z, float beside)
    {
        foreach (var ford in Fords)
        {
            if (ford.Holds(new(x, z), beside))
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// How many metres the stones of a ford go up or down the river, past the place where the rules end it. The number goes
    /// up and down between the banks, so that no straight line goes over the river.
    /// </summary>
    /// <param name="at">A place as the ford sees it.</param>
    public static float FordBend(Ford ford, System.Numerics.Vector2 at)
    {
        var (row, layer) = ((ford.Middle.X + ford.Middle.Y) / 7, at.Y < 0 ? 246 : 247);
        var start = SoftNoise.Hash((int)ford.Middle.X, (int)ford.Middle.Y, layer) * Mathf.Tau;

        // The noise alone is nearly straight in some rivers.
        var bend = 0.5f + (Mathf.Sin((at.X * 0.72f) + start) * 0.28f) + ((SoftNoise.Smooth(at.X / 2.6f, row, layer + 2) - 0.5f) * 0.6f);
        return Mathf.Lerp(-1.2f, MostBend, Mathf.Clamp(bend, 0, 1));
    }

    /// <summary>The stones that stand in the river.</summary>
    public IReadOnlyList<RiverStone> Stones => _stones.Value;

    public float Height(int column, int row) =>
        Known(column, row, out var place) ? _height[place] : Shape(column, row).Height;

    /// <summary>The water over the corner. It is negative on dry ground.</summary>
    public float Depth(int column, int row) =>
        Known(column, row, out var place) ? _depth[place] : Shape(column, row).Depth;

    public Vector3 Normal(int column, int row, int step = 1) =>
        new Vector3(
            Height(column - step, row) - Height(column + step, row),
            2 * step * Cell,
            Height(column, row - step) - Height(column, row + step)).Normalized();

    public float HeightAt(float x, float z) => Blend(_heightOf, x, z);

    /// <summary>The water over a place, and negative on dry ground. It fits the mesh of the water, but <see cref="DepthAt"/> goes in steps.</summary>
    public float WaterAt(float x, float z) => Blend(_depthOf, x, z);

    // The two flat triangles of each cell, as the meshes have them.
    private static float Blend(Func<int, int, float> corner, float x, float z)
    {
        var (column, row) = (Mathf.FloorToInt(x / Cell), Mathf.FloorToInt(z / Cell));
        var (east, south) = ((x / Cell) - column, (z / Cell) - row);
        var (northEast, southWest) = (corner(column + 1, row), corner(column, row + 1));
        if (east + south <= 1)
        {
            var northWest = corner(column, row);
            return northWest + ((northEast - northWest) * east) + ((southWest - northWest) * south);
        }
        var southEast = corner(column + 1, row + 1);
        return southEast + ((southWest - southEast) * (1 - east)) + ((northEast - southEast) * (1 - south));
    }

    public float DepthAt(float x, float z) => Depth(Mathf.RoundToInt(x / Cell), Mathf.RoundToInt(z / Cell));

    /// <summary>The value of the nearest corner, from a list with one value for each corner of the known area.</summary>
    public float Sample(float[] values, float x, float z) => values[Nearest(x, z)];

    /// <summary>The same for a list that has 255 in place of 1.</summary>
    public float Sample(byte[] values, float x, float z) => values[Nearest(x, z)] / 255f;

    private int Nearest(float x, float z)
    {
        var column = Math.Clamp(Mathf.RoundToInt(x / Cell) + Border, 0, Size - 1);
        var row = Math.Clamp(Mathf.RoundToInt(z / Cell) + Border, 0, Size - 1);
        return (row * Size) + column;
    }

    /// <summary>The distance in metres to the nearest water of the map.</summary>
    public float WaterDistance(int column, int row) =>
        _toWater[(Math.Clamp(row, 0, _land.Rows) * (_land.Columns + 1)) + Math.Clamp(column, 0, _land.Columns)];

    /// <summary>People can walk through the river here, or enter it from this bank. So nothing may stand in the way.</summary>
    public bool IsAtFord(float x, float z) => IsInFord(x, z, FordRoom);

    private bool Known(int column, int row, out int place)
    {
        place = ((row + Border) * Size) + column + Border;
        return column >= -Border && row >= -Border && column < Size - Border && row < Size - Border;
    }

    private (float Height, float Depth) Shape(int column, int row)
    {
        var (outEast, outSouth) = (Outside(column, _land.Columns), Outside(row, _land.Rows));
        if (outEast == 0 && outSouth == 0)
        {
            return Corner(column, row);
        }

        // Outside the map, the nearest edge continues. It moves from side to side, so the coast and the river bend.
        var (x, z) = (column * Cell, row * Cell);
        var atColumn = column + (Bend(z, 1) * Mathf.SmoothStep(0, 260, outSouth));
        var atRow = row + (Bend(x, 5) * Mathf.SmoothStep(0, 260, outEast));
        var (height, depth, near) = Between(atColumn, atRow);
        var away = Mathf.Sqrt((outEast * outEast) + (outSouth * outSouth));
        var inland = Mathf.SmoothStep(18, 170, near) * Mathf.SmoothStep(10, 300, away);
        var tall = 26 + (Mathf.SmoothStep(500, 2600, away) * 210);
        var hills = Mathf.Pow(SoftNoise.Rough((x / 460) + _horizon.X, (z / 460) + _horizon.Y, 40), 1.7f) * tall * inland;
        var added = hills + (column < 0 ? Island(x, z) : 0);
        return (height + added, depth - added);
    }

    // Rocky islands far out in the sea give the horizon a shape.
    private float Island(float x, float z)
    {
        var place = Mathf.SmoothStep(0.52f, 0.86f, SoftNoise.Smooth((x / 900) + _horizon.X, (z / 900) + _horizon.Y, 60));
        var far = Mathf.SmoothStep(-900, -1500, x) * (1 - Mathf.SmoothStep(-3300, -3900, x));
        return place * far * (60 + (SoftNoise.Rough((x / 230) + _horizon.X, (z / 230) + _horizon.Y, 61) * 190));
    }

    // Each land has its own mountains. The text of a land is different for each seed.
    private static Vector2 HorizonOf(SimLand land)
    {
        var hash = 2166136261u;
        foreach (var letter in land.ToString())
        {
            hash = unchecked((hash ^ letter) * 16777619u);
        }
        return new((hash & 0xFFFF) / 97f, (hash >> 16) / 97f);
    }

    private static float Bend(float along, int layer) => (SoftNoise.Smooth(along / 210, 0.5f, layer) - 0.5f) * 75;

    private static float Outside(int place, int end) => Math.Max(Math.Max(-place, place - end), 0) * Cell;

    private (float Height, float Depth) Corner(int column, int row)
    {
        var height = _land.CornerHeight(column, row);
        var water = _land.CornerWater(column, row);
        if (water == SimLand.NoWater)
        {
            return (height / 1000f, Dry);
        }
        var depth = (water - height) / 1000f;
        var seen = depth > 0 ? Seen(depth, new(column * Cell, row * Cell)) : depth;
        return ((height / 1000f) + depth - seen, seen);
    }

    // The depth of the picture. In a ford, the bed goes down faster at the bank and is flat in the middle, so the legs are in
    // the water from the first steps. Beside it, the rules let the bed fall 1.2 m from one corner to the next. Through
    // clear water that is a straight line over the river, so here it falls slowly.
    private float Seen(float depth, System.Numerics.Vector2 place)
    {
        foreach (var ford in Fords)
        {
            if (!ford.Holds(place, Slope + MostBend))
            {
                continue;
            }
            if (depth <= RulesDepth + 0.02f)
            {
                return WadingDepth * (1 - Mathf.Pow(1 - Mathf.Min(depth / RulesDepth, 1), 1.7f));
            }
            var at = ford.From(place);
            var beyond = Mathf.Abs(at.Y) - ford.Along - Mathf.Max(FordBend(ford, at), 0);
            return Mathf.Lerp(Mathf.Min(depth, WadingDepth + 0.1f), depth, Mathf.SmoothStep(-1, Slope, beyond + (SoftNoise.Hash((int)place.X, (int)place.Y, 243) * 1.6f)));
        }
        return depth;
    }

    private (float Height, float Depth, float Near) Between(float column, float row)
    {
        column = Mathf.Clamp(column, 0, _land.Columns);
        row = Mathf.Clamp(row, 0, _land.Rows);
        var (left, top) = ((int)column, (int)row);
        var (a, b) = (Corner(left, top), Corner(left + 1, top));
        var (c, d) = (Corner(left, top + 1), Corner(left + 1, top + 1));
        var (across, down) = (column - left, row - top);
        return (
            Mathf.Lerp(Mathf.Lerp(a.Height, b.Height, across), Mathf.Lerp(c.Height, d.Height, across), down),
            Mathf.Lerp(Mathf.Lerp(a.Depth, b.Depth, across), Mathf.Lerp(c.Depth, d.Depth, across), down),
            WaterDistance(left, top));
    }

    private static float[] DistanceToWater(SimLand land)
    {
        var wide = land.Columns + 1;
        return Distances.To(wide, land.Rows + 1, i => land.CornerWater(i % wide, i / wide) > land.CornerHeight(i % wide, i / wide));
    }
}
