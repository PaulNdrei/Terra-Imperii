using Terra.Sim.Core;

namespace Terra.Sim.Terrain.Generation;

/// <summary>The land while the stages make it: one value for each corner.</summary>
internal sealed class LandDraft
{
    public const int Columns = 384;
    public const int Rows = 384;
    public const int Width = Columns * Land.CellSize;
    public const int Depth = Rows * Land.CellSize;
    public const int Count = (Columns + 1) * (Rows + 1);

    public int[] Height { get; } = new int[Count];

    public int[] Water { get; } = [.. Enumerable.Repeat(Land.NoWater, Count)];

    public Ground[] Ground { get; } = [.. Enumerable.Repeat(Terrain.Ground.Grass, Count)];

    /// <summary>The distance to the nearest river.</summary>
    public int[] Fresh { get; } = new int[Count];

    /// <summary>The distance to the shore line, positive on the land side.</summary>
    public int[] Inland { get; } = new int[Count];

    /// <summary>The corners in the bed of the river, and under its water or not.</summary>
    public bool[] Channel { get; } = new bool[Count];

    public static int At(int c, int r) => (r * (Columns + 1)) + c;

    public static int Nearest(int x, int z) =>
        At(
            Math.Clamp((x + (Land.CellSize / 2)) / Land.CellSize, 0, Columns),
            Math.Clamp((z + (Land.CellSize / 2)) / Land.CellSize, 0, Rows));

    /// <summary>The slope at a corner, in percent.</summary>
    public int Slope(int c, int r)
    {
        long east = Height[At(Math.Min(c + 1, Columns), r)] - Height[At(Math.Max(c - 1, 0), r)];
        long south = Height[At(c, Math.Min(r + 1, Rows))] - Height[At(c, Math.Max(r - 1, 0))];
        return (int)(WholeMath.Root((east * east) + (south * south)) * 100 / (2 * Land.CellSize));
    }
}
