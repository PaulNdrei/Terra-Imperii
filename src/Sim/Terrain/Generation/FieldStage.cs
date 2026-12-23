using Terra.Sim.Core;

namespace Terra.Sim.Terrain.Generation;

/// <summary>The sea, the beach, and the distance to fresh water.</summary>
internal static class FieldStage
{
    // A step to the side is 5, and a diagonal step is 7: close to the true distance (chamfer distance).
    private const int Straight = 5;
    private const int Diagonal = 7;
    private const int Far = int.MaxValue / 2;

    public static void Run(LandDraft draft, FixedNoise noise)
    {
        Sea(draft);
        Beach(draft, noise);
        FreshWater(draft);
    }

    private static void Sea(LandDraft draft)
    {
        var wet = new bool[LandDraft.Count];
        for (var index = 0; index < LandDraft.Count; index++)
        {
            if (draft.Height[index] < 0 && draft.Inland[index] < 0)
            {
                wet[index] = true;
                draft.Water[index] = 0;
                draft.Ground[index] = Ground.Sea;
            }
        }
        // The dry corners next to the sea get its level too.
        for (var r = 0; r <= LandDraft.Rows; r++)
        {
            for (var c = 0; c <= LandDraft.Columns; c++)
            {
                if (!wet[LandDraft.At(c, r)])
                {
                    continue;
                }
                for (var i = 0; i < 9; i++)
                {
                    var column = Math.Clamp(c + (i % 3) - 1, 0, LandDraft.Columns);
                    var row = Math.Clamp(r + (i / 3) - 1, 0, LandDraft.Rows);
                    var next = LandDraft.At(column, row);
                    if (draft.Water[next] == Land.NoWater)
                    {
                        draft.Water[next] = 0;
                    }
                }
            }
        }
    }

    private static void Beach(LandDraft draft, FixedNoise noise)
    {
        for (var r = 0; r <= LandDraft.Rows; r++)
        {
            for (var c = 0; c <= LandDraft.Columns; c++)
            {
                var index = LandDraft.At(c, r);
                var width = 22_000 + (int)(16_000L * noise.At(30, c * Land.CellSize, r * Land.CellSize, 48_000) / WholeMath.One);
                if (draft.Ground[index] == Ground.Grass && draft.Inland[index] < width && draft.Height[index] < 2_500)
                {
                    draft.Ground[index] = Ground.Sand;
                }
            }
        }
    }

    // Two passes over the grid: one from the north-west and one from the south-east.
    private static void FreshWater(LandDraft draft)
    {
        for (var index = 0; index < LandDraft.Count; index++)
        {
            draft.Fresh[index] = draft.Ground[index] == Ground.River ? 0 : Far;
        }
        for (var pass = 0; pass < 2; pass++)
        {
            var way = pass == 0 ? 1 : -1;
            for (var i = 0; i < LandDraft.Count; i++)
            {
                var index = pass == 0 ? i : LandDraft.Count - 1 - i;
                var (c, r) = (index % (LandDraft.Columns + 1), index / (LandDraft.Columns + 1));
                Reach(draft.Fresh, index, c - way, r, Straight);
                Reach(draft.Fresh, index, c, r - way, Straight);
                Reach(draft.Fresh, index, c - way, r - way, Diagonal);
                Reach(draft.Fresh, index, c + way, r - way, Diagonal);
            }
        }
        for (var index = 0; index < LandDraft.Count; index++)
        {
            draft.Fresh[index] = (int)Math.Min(int.MaxValue, (long)draft.Fresh[index] * Land.CellSize / Straight);
        }
    }

    private static void Reach(int[] distance, int index, int c, int r, int step)
    {
        if (c >= 0 && r >= 0 && c <= LandDraft.Columns && r <= LandDraft.Rows)
        {
            distance[index] = Math.Min(distance[index], distance[LandDraft.At(c, r)] + step);
        }
    }
}
