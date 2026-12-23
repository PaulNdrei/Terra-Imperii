using Terra.Sim.Core;
using Terra.Sim.Terrain.Generation;

namespace Terra.Sim.Terrain.Maps;

/// <summary>The coast, the hills and the plants of a real place. It stands in the place of <see cref="HeightStage"/>.</summary>
internal static class RealStage
{
    private const int One = WholeMath.One;

    // Dry land stays above the sea, whatever the small shapes do.
    private const int Lowest = 100;

    public static LandDraft Run(RealMap map, FixedNoise noise)
    {
        var draft = new LandDraft(map);
        for (var r = 0; r <= map.Rows; r++)
        {
            for (var c = 0; c <= map.Columns; c++)
            {
                draft.Height[draft.At(c, r)] = map.HeightAt(c, r);
            }
        }
        Shore(draft);
        for (var index = 0; index < draft.Count; index++)
        {
            var (x, z) = (index % (draft.Columns + 1) * Land.CellSize, index / (draft.Columns + 1) * Land.CellSize);
            var (height, inland) = (draft.Height[index], draft.Inland[index]);
            draft.Height[index] = inland < 0 ? HeightStage.Base(inland) : Math.Max(Lowest, height + Small(noise, x, z, height, inland));
        }
        return draft;
    }

    // The distance to the other side of the shore, for the sea and for the land.
    private static void Shore(LandDraft draft)
    {
        var toLand = new int[draft.Count];
        for (var index = 0; index < draft.Count; index++)
        {
            (draft.Inland[index], toLand[index]) = draft.Height[index] < 0 ? (0, Distances.Far) : (Distances.Far, 0);
        }
        Distances.Spread(draft, draft.Inland);
        Distances.Spread(draft, toLand);
        for (var index = 0; index < draft.Count; index++)
        {
            draft.Inland[index] -= toLand[index];
        }
    }

    // The Earth is known only at each 460 metres, so the shapes between them come from the noise. High ground is rough.
    private static int Small(FixedNoise noise, int x, int z, int height, int inland)
    {
        var bumps = 500L * noise.At(6, x, z, 32_000) / One;
        var rocks = Math.Min(height, 40_000) / 12L * (noise.At(60, x, z, 56_000) + (noise.At(61, x, z, 24_000) / 3)) / One;
        return (int)((bumps + rocks) * WholeMath.Smooth(inland, 6_000, 60_000) / One);
    }
}
