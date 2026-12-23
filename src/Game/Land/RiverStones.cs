using Godot;

namespace Terra.Game.Land;

/// <summary>A stone that stands in the river. Its size is the length from its middle to its side.</summary>
internal readonly record struct RiverStone(Vector3 Place, float Size, float Turn);

/// <summary>
/// The stones in the shallow water of the river. The plants draw them, and the water makes foam around them, so both
/// must know the same places. They are only for the eye.
/// </summary>
internal static class RiverStones
{
    /// <summary>The top of the shape of a stone, for a size of 1.</summary>
    public const float Top = 0.55f;

    // The rules let people walk through shallow water. A stone stands only beside a deep place, so never in a ford.
    private const float DeepEnough = 1.05f;
    private const int DeepCells = 3;

    /// <summary>All stones of the known area. The same land always has the same stones.</summary>
    public static List<RiverStone> Find(Relief relief)
    {
        var lists = new List<RiverStone>[relief.Size];
        Parallel.For(0, relief.Size, row =>
        {
            lists[row] = [];
            for (var column = 0; column < relief.Size; column++)
            {
                if (At(relief, column - Relief.Border, row - Relief.Border) is { } stone)
                {
                    lists[row].Add(stone);
                }
            }
        });
        return [.. lists.SelectMany(list => list)];
    }

    private static RiverStone? At(Relief relief, int column, int row)
    {
        if (relief.Depth(column, row) is <= 0 or > 1)
        {
            return null;
        }
        float Any(int layer) => SoftNoise.Hash(column, row, layer);
        var (x, z) = ((column + Any(220) - 0.5f) * Relief.Cell, (row + Any(221) - 0.5f) * Relief.Cell);
        var depth = relief.DepthAt(x, z);
        var height = relief.HeightAt(x, z);

        // Groups with long empty parts between them. The sea has its own shore.
        var group = Mathf.SmoothStep(0.56f, 0.72f, SoftNoise.Smooth(x / 13, z / 13, 222));
        if (depth is < 0.05f or > 0.45f || height + depth < 0.12f || Any(223) > group * 0.42f || !IsBesideDeep(relief, column, row))
        {
            return null;
        }
        return new(new(x, height, z), (depth + 0.08f + (Any(224) * Any(224) * 0.3f)) / Top, Any(225) * Mathf.Tau);
    }

    private static bool IsBesideDeep(Relief relief, int column, int row)
    {
        for (var i = 0; i < 8; i++)
        {
            var way = Vector2.Right.Rotated(i * Mathf.Tau / 8) * DeepCells;
            if (relief.Depth(column + Mathf.RoundToInt(way.X), row + Mathf.RoundToInt(way.Y)) > DeepEnough)
            {
                return true;
            }
        }
        return false;
    }
}
