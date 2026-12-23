namespace Terra.Sim.Terrain.Generation;

/// <summary>The distance from each corner to the nearest one of some corners.</summary>
internal static class Distances
{
    /// <summary>The value of a corner that is no goal, before <see cref="Spread"/>.</summary>
    public const int Far = int.MaxValue / 2;

    // A step to the side is 5, and a diagonal step is 7: close to the true distance (chamfer distance).
    private const int Straight = 5;
    private const int Diagonal = 7;

    /// <summary>Turns a list with 0 at each goal and <see cref="Far"/> at the others into distances in millimetres.</summary>
    public static void Spread(LandDraft draft, int[] distance)
    {
        void Reach(int index, int c, int r, int step)
        {
            if (c >= 0 && r >= 0 && c <= draft.Columns && r <= draft.Rows)
            {
                distance[index] = Math.Min(distance[index], distance[draft.At(c, r)] + step);
            }
        }
        // Two passes over the grid: one from the north-west and one from the south-east.
        for (var pass = 0; pass < 2; pass++)
        {
            var way = pass == 0 ? 1 : -1;
            for (var i = 0; i < draft.Count; i++)
            {
                var index = pass == 0 ? i : draft.Count - 1 - i;
                var (c, r) = (index % (draft.Columns + 1), index / (draft.Columns + 1));
                Reach(index, c - way, r, Straight);
                Reach(index, c, r - way, Straight);
                Reach(index, c - way, r - way, Diagonal);
                Reach(index, c + way, r - way, Diagonal);
            }
        }
        for (var index = 0; index < draft.Count; index++)
        {
            distance[index] = (int)Math.Min(int.MaxValue, (long)distance[index] * Land.CellSize / Straight);
        }
    }
}
