namespace Terra.Sim.Terrain.Generation;

/// <summary>
/// Smooths the water of the river. Each corner has the level of its nearest place on the line, so two corners
/// that are side by side can have levels far apart, where the river bends.
/// </summary>
internal static class RiverWater
{
    // The most that the level changes from one corner to the next.
    private const int Step = 100;

    public static void Settle(LandDraft draft)
    {
        var carved = (int[])draft.Water.Clone();
        NeverRise(draft);
        Level(draft);
        // The bed moves with its water, so that the depth and the fords stay as they were.
        for (var index = 0; index < LandDraft.Count; index++)
        {
            if (draft.Channel[index] && draft.Ground[index] != Ground.Sea)
            {
                draft.Height[index] += draft.Water[index] - carved[index];
            }
        }
        RaiseBanks(draft);
    }

    // From the sea up through the water: a corner below the one before it, on the way down, comes up to it.
    private static void NeverRise(LandDraft draft)
    {
        var seen = new bool[LandDraft.Count];
        var open = new PriorityQueue<int, long>();
        void Add(int index)
        {
            seen[index] = true;
            open.Enqueue(index, Priority(draft, index));
        }
        for (var index = 0; index < LandDraft.Count; index++)
        {
            if (draft.Ground[index] == Ground.Sea)
            {
                Add(index);
            }
        }
        Span<int> around = stackalloc int[8];
        while (open.TryDequeue(out var index, out _))
        {
            foreach (var next in around[..Around(index, around)])
            {
                if (!seen[next] && draft.Ground[next] == Ground.River)
                {
                    draft.Water[next] = Math.Max(draft.Water[next], draft.Water[index]);
                    Add(next);
                }
            }
        }
    }

    // From the lowest water out: no corner stays more than one step above its neighbour.
    private static void Level(LandDraft draft)
    {
        var open = new PriorityQueue<int, long>();
        for (var index = 0; index < LandDraft.Count; index++)
        {
            if (draft.Water[index] != Land.NoWater)
            {
                open.Enqueue(index, Priority(draft, index));
            }
        }
        Span<int> around = stackalloc int[8];
        while (open.TryDequeue(out var index, out var priority))
        {
            if (priority >> 32 != draft.Water[index])
            {
                continue;
            }
            foreach (var next in around[..Around(index, around)])
            {
                if (draft.Water[next] != Land.NoWater && draft.Water[next] > draft.Water[index] + Step)
                {
                    draft.Water[next] = draft.Water[index] + Step;
                    open.Enqueue(next, Priority(draft, next));
                }
            }
        }
    }

    // A dry corner is at least as high as its own water and the water of the river beside it.
    private static void RaiseBanks(LandDraft draft)
    {
        bool Wet(int index) => draft.Channel[index] && draft.Height[index] < draft.Water[index];
        Span<int> around = stackalloc int[8];
        for (var index = 0; index < LandDraft.Count; index++)
        {
            if (draft.Water[index] == Land.NoWater || draft.Ground[index] == Ground.Sea || Wet(index))
            {
                continue;
            }
            var water = draft.Water[index];
            foreach (var next in around[..Around(index, around)])
            {
                if (Wet(next))
                {
                    water = Math.Max(water, draft.Water[next]);
                }
            }
            draft.Height[index] = Math.Max(draft.Height[index], water);
        }
    }

    // Lowest water first. The number of the corner is in the priority, so that equal levels never depend on .NET.
    private static long Priority(LandDraft draft, int index) => ((long)draft.Water[index] << 32) | (uint)index;

    // Writes the corners next to one corner, and returns how many there are.
    private static int Around(int index, Span<int> around)
    {
        var (c, r) = (index % (LandDraft.Columns + 1), index / (LandDraft.Columns + 1));
        var count = 0;
        for (var i = 0; i < 9; i++)
        {
            var (column, row) = (c + (i % 3) - 1, r + (i / 3) - 1);
            if (i != 4 && column >= 0 && row >= 0 && column <= LandDraft.Columns && row <= LandDraft.Rows)
            {
                around[count++] = LandDraft.At(column, row);
            }
        }
        return count;
    }
}
