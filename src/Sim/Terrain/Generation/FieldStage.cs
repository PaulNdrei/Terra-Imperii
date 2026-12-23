using Terra.Sim.Core;

namespace Terra.Sim.Terrain.Generation;

/// <summary>The sea, the beach, and the distance to fresh water.</summary>
internal static class FieldStage
{
    public static void Run(LandDraft draft, FixedNoise noise)
    {
        Sea(draft);
        Beach(draft, noise);
        FreshWater(draft);
    }

    private static void Sea(LandDraft draft)
    {
        var wet = new bool[draft.Count];
        for (var index = 0; index < draft.Count; index++)
        {
            if (draft.Height[index] < 0 && draft.Inland[index] < 0)
            {
                wet[index] = true;
                draft.Water[index] = 0;
                draft.Ground[index] = Ground.Sea;
            }
        }
        // The dry corners next to the sea get its level too.
        for (var r = 0; r <= draft.Rows; r++)
        {
            for (var c = 0; c <= draft.Columns; c++)
            {
                if (!wet[draft.At(c, r)])
                {
                    continue;
                }
                for (var i = 0; i < 9; i++)
                {
                    var column = Math.Clamp(c + (i % 3) - 1, 0, draft.Columns);
                    var row = Math.Clamp(r + (i / 3) - 1, 0, draft.Rows);
                    var next = draft.At(column, row);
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
        for (var r = 0; r <= draft.Rows; r++)
        {
            for (var c = 0; c <= draft.Columns; c++)
            {
                var index = draft.At(c, r);
                var width = 22_000 + (int)(16_000L * noise.At(30, c * Land.CellSize, r * Land.CellSize, 48_000) / WholeMath.One);
                if (draft.Ground[index] == Ground.Grass && draft.Inland[index] < width && draft.Height[index] < 2_500)
                {
                    draft.Ground[index] = Ground.Sand;
                }
            }
        }
    }

    private static void FreshWater(LandDraft draft)
    {
        for (var index = 0; index < draft.Count; index++)
        {
            draft.Fresh[index] = draft.Ground[index] == Ground.River ? 0 : Distances.Far;
        }
        Distances.Spread(draft, draft.Fresh);
    }
}
