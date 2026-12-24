using Godot;
using Ground = Terra.Sim.Terrain.Ground;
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

    private const float WalkingDepth = 0.45f;
    private const float MiddleOfRiver = 2.5f;
    private const float FordRoom = 13;

    private readonly SimLand _land;
    private readonly float[] _height;
    private readonly float[] _depth;
    private readonly float[] _toWater;
    private readonly Vector2 _horizon;
    private readonly Lazy<List<RiverStone>> _stones;
    private readonly Lazy<float[]> _toFord;

    public Relief(SimLand land)
    {
        _land = land;
        Size = land.Columns + (2 * Border);
        _toWater = DistanceToWater(land);
        _horizon = HorizonOf(land);
        _height = new float[Size * Size];
        _depth = new float[Size * Size];
        _stones = new(() => RiverStones.Find(this));
        _toFord = new(DistanceToFord);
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

    public float HeightAt(float x, float z)
    {
        var (column, row) = (Mathf.FloorToInt(x / Cell), Mathf.FloorToInt(z / Cell));
        var (east, south) = ((x / Cell) - column, (z / Cell) - row);
        var (northEast, southWest) = (Height(column + 1, row), Height(column, row + 1));
        if (east + south <= 1)
        {
            var northWest = Height(column, row);
            return northWest + ((northEast - northWest) * east) + ((southWest - northWest) * south);
        }
        var southEast = Height(column + 1, row + 1);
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
    public bool IsAtFord(float x, float z) => Sample(_toFord.Value, x, z) < FordRoom;

    // Low water far from its bank is a ford, because each other part of the river is deep there. The widest river is 16 m
    // wide. So this room around the middle of a ford also covers both of its banks, and the size of a stone.
    private float[] DistanceToFord()
    {
        var toBank = Distances.To(Size, Size, i => _depth[i] <= 0);
        return Distances.To(Size, Size, i => _depth[i] is > 0 and < WalkingDepth && toBank[i] > MiddleOfRiver && IsRiver(i));
    }

    // The low water of a beach is far from its bank too, but nobody crosses the sea. Nobody walks outside the map.
    private bool IsRiver(int place)
    {
        var (column, row) = ((place % Size) - Border, (place / Size) - Border);
        return column >= 0 && row >= 0 && column <= _land.Columns && row <= _land.Rows
            && _land.GroundAt(column * SimLand.CellSize, row * SimLand.CellSize) == Ground.River;
    }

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
        return (height / 1000f, water == SimLand.NoWater ? Dry : (water - height) / 1000f);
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
