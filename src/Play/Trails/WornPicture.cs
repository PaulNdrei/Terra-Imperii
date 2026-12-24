using Terra.Sim.Terrain;
using Terra.Sim.Trails;

namespace Terra.Play.Trails;

/// <summary>
/// Paints the worn ground from above, for the screen. One point is one cell, and each path is soft at its sides. It uses
/// its lists again, so only one thread can paint at a time.
/// </summary>
/// <param name="size">The cells on each side of the map.</param>
public sealed class WornPicture(int size)
{
    // People go in a row of single cells. The sides take a part of the wear, and this gives the middle its strength back.
    private const int Middle = 4;
    private const int All = 10;

    // Many paths cross in the middle of a town. A cell with more feet than the ground around it gets stronger, so the
    // player still sees the ways there. Both numbers are tenths.
    private const int Own = 4;
    private const int More = 18;
    private const int Reach = 3;

    // From here a flower is less than half as tall. `untrodden` in `common.gdshaderinc` has the same limits.
    private const int NoFlowers = 255 * 36 / 100;

    private readonly int[] _sums = new int[size * size];
    private readonly int[] _rows = new int[size * size];
    private readonly int[] _around = new int[size * size];

    /// <summary>A flower at this place still stands. The place is in metres, and it can be outside the map.</summary>
    public static bool HasFlowers(byte[] picture, int size, float x, float z)
    {
        const float cell = Land.CellSize / 1000f;
        var (c, r) = (Math.Floor(x / cell), Math.Floor(z / cell));
        return c < 0 || r < 0 || c >= size || r >= size || picture[((int)r * size) + (int)c] < NoFlowers;
    }

    /// <param name="ground">The wear of the rules.</param>
    /// <returns>From 0 to 255 for each cell, row after row. The border of the map is always 0.</returns>
    public byte[] Paint(WornGround ground)
    {
        Array.Clear(_sums);
        foreach (var patch in ground.Patches)
        {
            var corner = patch.Corner;
            for (var i = 0; i < patch.Wear.Length; i++)
            {
                if (patch.Wear[i] == 0)
                {
                    continue;
                }

                // The first feet show the most. So the way of a few people to a well is already a line in the grass.
                var wear = (int)Math.Sqrt((double)patch.Wear[i] * WornGround.Most);
                var (column, row) = (corner.C + (i % WornPatch.Side), corner.R + (i / WornPatch.Side));
                for (var beside = 0; beside < 9; beside++)
                {
                    var (east, south) = ((beside % 3) - 1, (beside / 3) - 1);
                    var (c, r) = (column + east, row + south);
                    if (c > 0 && r > 0 && c < size - 1 && r < size - 1)
                    {
                        _sums[(r * size) + c] += wear * (Middle >> (Math.Abs(east) + Math.Abs(south)));
                    }
                }
            }
        }
        Mean();
        var picture = new byte[_sums.Length];
        for (var i = 0; i < picture.Length; i++)
        {
            picture[i] = (byte)Math.Clamp(((_sums[i] * Own) + ((_sums[i] - _around[i]) * More)) * 255L / (10L * All * WornGround.Most), 0, 255);
        }
        return picture;
    }

    // The mean of the square around each cell: first along the rows, then along the columns.
    private void Mean()
    {
        for (var i = 0; i < size; i++)
        {
            Slide(_sums, _rows, i * size, 1, size);
        }
        for (var i = 0; i < size; i++)
        {
            Slide(_rows, _around, i, size, size);
        }
    }

    private static void Slide(int[] from, int[] to, int first, int step, int count)
    {
        var sum = 0;
        for (var i = -Reach; i < count; i++)
        {
            sum += i + Reach < count ? from[first + ((i + Reach) * step)] : 0;
            sum -= i - Reach - 1 >= 0 ? from[first + ((i - Reach - 1) * step)] : 0;
            if (i >= 0)
            {
                to[first + (i * step)] = sum / ((2 * Reach) + 1);
            }
        }
    }
}
