using Terra.Sim.Core;

namespace Terra.Sim.Terrain.Generation;

/// <summary>One stone quarry site: a rocky hillside with ledges, and outcrops on it.</summary>
internal static class StoneStage
{
    public const int Outcrops = 16;

    private const int One = WholeMath.One;
    private const int Block = 16_000;
    private const int Radius = 45_000;
    private const int Ledge = 3_000;

    // The wished site first, then easier ones, so that each seed has stone.
    private static readonly (int Low, int High, int Flat, int Steep, int River)[] Limits =
    [
        (10_000, 30_000, 15, 35, 100_000),
        (6_000, 35_000, 8, 45, 80_000),
        (3_000, 60_000, 3, 60, 60_000),
        (1_000, 100_000, 0, 1_000, 30_000),
    ];

    public static (int X, int Z) Run(LandDraft draft, FixedNoise noise)
    {
        var (x, z) = Site(draft);
        Raise(draft, noise, x, z);
        return (x, z);
    }

    private static (int X, int Z) Site(LandDraft draft)
    {
        const int cells = Block / Land.CellSize;
        foreach (var limit in Limits)
        {
            var best = long.MinValue;
            (int X, int Z) site = default;
            for (var row = 4; row < (LandDraft.Rows / cells) - 4; row++)
            {
                for (var column = 4; column < (LandDraft.Columns / cells) - 4; column++)
                {
                    var (c, r) = ((column * cells) + (cells / 2), (row * cells) + (cells / 2));
                    var height = draft.Height[LandDraft.At(c, r)];
                    var slope = 0;
                    for (var i = 0; i < 9; i++)
                    {
                        slope += draft.Slope(c + (((i % 3) - 1) * 3), r + (((i / 3) - 1) * 3));
                    }
                    slope /= 9;
                    if (height < limit.Low || height > limit.High || slope < limit.Flat || slope > limit.Steep
                        || draft.Fresh[LandDraft.At(c, r)] < limit.River)
                    {
                        continue;
                    }
                    // The settlers begin near the middle of the map: a site a short walk from it is the best.
                    long across = (c * Land.CellSize) - (LandDraft.Width / 2);
                    long down = (r * Land.CellSize) - (LandDraft.Depth / 2);
                    var away = WholeMath.Root((across * across) + (down * down));
                    long score = 10_000 - (Math.Abs(slope - 22) * 200) - (Math.Abs(height - 18_000) / 20) - (Math.Abs(away - 220_000) / 60);
                    if (score > best)
                    {
                        (best, site) = (score, (c * Land.CellSize, r * Land.CellSize));
                    }
                }
            }
            if (best != long.MinValue)
            {
                return site;
            }
        }
        return (LandDraft.Width * 3 / 4, LandDraft.Depth / 4);
    }

    private static void Raise(LandDraft draft, FixedNoise noise, int x, int z)
    {
        for (var r = 0; r <= LandDraft.Rows; r++)
        {
            for (var c = 0; c <= LandDraft.Columns; c++)
            {
                var (atX, atZ) = (c * Land.CellSize, r * Land.CellSize);
                long across = atX - x;
                long down = atZ - z;
                var index = LandDraft.At(c, r);
                var distance = WholeMath.Root((across * across) + (down * down));
                var edge = Radius + (12_000L * noise.At(20, atX, atZ, 28_000) / One);
                if (distance >= edge || draft.Ground[index] != Ground.Grass || draft.Height[index] <= 0)
                {
                    continue;
                }
                draft.Ground[index] = Ground.Stone;
                // Flat shelves with short steep faces between them.
                var height = draft.Height[index] + (int)(1_500L * noise.At(21, atX, atZ, 20_000) / One);
                var shelf = height / Ledge * Ledge;
                var ledged = shelf + (int)((long)Ledge * WholeMath.Smooth(height - shelf, Ledge / 2, Ledge) / One);
                var share = WholeMath.Smooth(edge - distance, 0, 10_000) * 6L / 10;
                draft.Height[index] += (int)((ledged - draft.Height[index]) * share / One);
            }
        }
    }

    /// <summary>Places for the rocks, spread over the stone ground.</summary>
    public static List<(int X, int Z)> Rocks(LandDraft draft, FixedNoise noise, (int X, int Z) site, Reach reach)
    {
        const int spacing = 7_000;
        const int rings = Radius / spacing;
        var found = new List<(ulong Order, int X, int Z)>();
        for (var row = -rings; row <= rings; row++)
        {
            for (var column = -rings; column <= rings; column++)
            {
                var x = site.X + (column * spacing) + noise.Below(3_000, 22, column, row) - 1_500;
                var z = site.Z + (row * spacing) + noise.Below(3_000, 23, column, row) - 1_500;
                if (x >= 0 && z >= 0 && x <= LandDraft.Width && z <= LandDraft.Depth
                    && draft.Ground[LandDraft.Nearest(x, z)] == Ground.Stone && reach.Beside(x, z))
                {
                    found.Add((noise.Hash(24, column, row), x, z));
                }
            }
        }
        return [.. found.OrderBy(rock => rock.Order).Take(Outcrops).Select(rock => (rock.X, rock.Z))];
    }
}
