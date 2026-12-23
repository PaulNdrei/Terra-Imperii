using Terra.Sim.Trails;

namespace Terra.Play.Trails;

/// <summary>The worn ground from above, for the screen. One point is one cell, and each path is soft at its sides.</summary>
public static class WornPicture
{
    // People go in a row of single cells. The sides take a part of the wear, and this gives the middle its strength back.
    private const int Middle = 4;
    private const int All = 10;

    // Many paths cross in the middle of a town. A cell with more feet than the ground around it gets stronger, so the
    // player still sees the ways there. Both numbers are tenths.
    private const int Own = 4;
    private const int More = 18;
    private const int Reach = 3;

    /// <param name="ground">The wear of the rules.</param>
    /// <param name="size">The cells on each side of the map.</param>
    /// <returns>From 0 to 255 for each cell, row after row. The border of the map is always 0.</returns>
    public static byte[] Paint(WornGround ground, int size)
    {
        var sums = new int[size * size];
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
                        sums[(r * size) + c] += wear * (Middle >> (Math.Abs(east) + Math.Abs(south)));
                    }
                }
            }
        }
        var around = Mean(sums, size);
        return [.. sums.Select((sum, i) => (byte)Math.Clamp(((sum * Own) + ((sum - around[i]) * More)) * 255L / (10L * All * WornGround.Most), 0, 255))];
    }

    // The mean of the square around each cell: first along the rows, then along the columns.
    private static int[] Mean(int[] values, int size)
    {
        var (rows, all) = (new int[values.Length], new int[values.Length]);
        for (var i = 0; i < size; i++)
        {
            Slide(values, rows, i * size, 1, size);
        }
        for (var i = 0; i < size; i++)
        {
            Slide(rows, all, i, size, size);
        }
        return all;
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
