using Terra.Sim.Core;

namespace Terra.Sim.Terrain.Generation;

/// <summary>The flat ground near the river where the first settlers begin.</summary>
internal static class StartSite
{
    private const int Spacing = 8_000;
    private const int Side = 40_000;

    // The wished distance to the river first, then easier ones.
    private static readonly (int Near, int Far, int Margin)[] Limits =
        [(40_000, 120_000, 120_000), (30_000, 200_000, 60_000), (10_000, int.MaxValue, 20_000)];

    public static Position Find(LandDraft draft)
    {
        foreach (var limit in Limits)
        {
            var best = long.MaxValue;
            var site = new Position(0, 0);
            for (var z = limit.Margin; z <= LandDraft.Depth - limit.Margin; z += Spacing)
            {
                for (var x = limit.Margin; x <= LandDraft.Width - limit.Margin; x += Spacing)
                {
                    var river = draft.Fresh[LandDraft.Nearest(x, z)];
                    if (river < limit.Near || river > limit.Far || Range(draft, x, z) is not { } range)
                    {
                        continue;
                    }
                    // Flat first. Of two flat places, the one near the middle of the map.
                    long across = x - (LandDraft.Width / 2);
                    long down = z - (LandDraft.Depth / 2);
                    var score = range + (WholeMath.Root((across * across) + (down * down)) / 150);
                    if (score < best)
                    {
                        (best, site) = (score, new(x, z));
                    }
                }
            }
            if (best != long.MaxValue)
            {
                return site;
            }
        }
        return new(LandDraft.Width / 2, LandDraft.Depth / 2);
    }

    // The height between the lowest and the highest corner of the square, or nothing if it is not all grass.
    private static int? Range(LandDraft draft, int x, int z)
    {
        var low = int.MaxValue;
        var high = int.MinValue;
        for (var atZ = z - (Side / 2); atZ <= z + (Side / 2); atZ += Land.CellSize)
        {
            for (var atX = x - (Side / 2); atX <= x + (Side / 2); atX += Land.CellSize)
            {
                var index = LandDraft.Nearest(atX, atZ);
                if (draft.Ground[index] != Ground.Grass)
                {
                    return null;
                }
                low = Math.Min(low, draft.Height[index]);
                high = Math.Max(high, draft.Height[index]);
            }
        }
        return high - low;
    }
}
