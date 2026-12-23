using Terra.Sim.Core;

namespace Terra.Sim.Terrain.Generation;

/// <summary>Trees in groups, with some alone, and open ground around the start.</summary>
internal static class ForestStage
{
    private const int One = WholeMath.One;
    private const int Slot = 4_000;
    private const int Jitter = 1_500;
    private const int Clear = 40_000;

    public static IEnumerable<(Position At, Tree Tree)> Grow(LandDraft draft, FixedNoise noise, Position start)
    {
        for (var row = 0; row < LandDraft.Depth / Slot; row++)
        {
            for (var column = 0; column < LandDraft.Width / Slot; column++)
            {
                var x = (column * Slot) + (Slot / 2) + noise.Below((2 * Jitter) + 1, 40, column, row) - Jitter;
                var z = (row * Slot) + (Slot / 2) + noise.Below((2 * Jitter) + 1, 41, column, row) - Jitter;
                var index = LandDraft.Nearest(x, z);
                if (noise.Below(1000, 42, column, row) >= Chance(noise, x, z, start) || !Fits(draft, x, z, index))
                {
                    continue;
                }
                var kind = draft.Height[index] > 18_000 ? TreeKind.Pine : TreeKind.Broadleaf;
                var size = 750 + noise.Below(501, 43, column, row);
                yield return (new(x, z), new(kind, size, noise.Below(360, 44, column, row)));
            }
        }
    }

    // In thousandths.
    private static long Chance(FixedNoise noise, int x, int z, Position start)
    {
        long across = x - start.X;
        long down = z - start.Z;
        var distance = WholeMath.Root((across * across) + (down * down));
        if (distance < Clear)
        {
            return 0;
        }
        var shape = noise.At(45, x, z, 112_000) + (noise.At(46, x, z, 40_000) / 2);
        var forest = WholeMath.Smooth(shape, 100, 1_300) * 850L / One;
        // Fields around the start: the forest thickens with the distance.
        return 7 + (forest * WholeMath.Smooth(distance, Clear, 130_000) / One);
    }

    // Not on sand, stone or in water, not on a low or a steep place, and not within 4 m of water.
    private static bool Fits(LandDraft draft, int x, int z, int index)
    {
        if (draft.Ground[index] != Ground.Grass || draft.Height[index] < 2_000 || draft.Fresh[index] < 4_000)
        {
            return false;
        }
        var (c, r) = (index % (LandDraft.Columns + 1), index / (LandDraft.Columns + 1));
        if (draft.Slope(c, r) > 45)
        {
            return false;
        }
        for (var i = 0; i < 9; i++)
        {
            var next = LandDraft.Nearest(x + (((i % 3) - 1) * Land.CellSize), z + (((i / 3) - 1) * Land.CellSize));
            if (draft.Ground[next] is Ground.Stone or Ground.Sea or Ground.River)
            {
                return false;
            }
        }
        return true;
    }
}
