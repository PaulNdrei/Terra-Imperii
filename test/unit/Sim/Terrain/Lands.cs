using System.Collections.Concurrent;
using Terra.Sim.Core;
using Terra.Sim.Terrain;

namespace Terra.Sim.Tests.Terrain;

// A land takes much longer to make than to read, so the tests share one for each seed. No test changes it.
internal static class Lands
{
    public const int Size = 768_000;

    private static readonly ConcurrentDictionary<ulong, Lazy<World>> Worlds = new();

    // Most tests want the first twenty lands. Made at the same time, no test waits for them one after another.
    private static readonly Lazy<bool> First = new(() => Parallel.For(1, 21, seed => Make((ulong)seed)).IsCompleted);

    public static World World(ulong seed) => First.Value ? Make(seed) : throw new InvalidOperationException();

    private static World Make(ulong seed) => Worlds.GetOrAdd(seed, key => new(() => NewGame.Create(GameChoices.Land(key), []))).Value;

    public static Land Of(ulong seed) => World(seed).All<Land>().Single().Component;

    /// <summary>The corner has water above the ground, and it is not the sea.</summary>
    public static bool IsRiver(Land land, int c, int r) =>
        land.GroundAt(c * Land.CellSize, r * Land.CellSize) == Ground.River;

    public static bool IsSea(Land land, int c, int r) => land.GroundAt(c * Land.CellSize, r * Land.CellSize) == Ground.Sea;

    public static IEnumerable<(int C, int R)> Corners(Land land) =>
        from r in Enumerable.Range(0, land.Rows + 1)
        from c in Enumerable.Range(0, land.Columns + 1)
        select (c, r);

    public static IEnumerable<(int C, int R)> Around(Land land, int c, int r) =>
        from dr in Enumerable.Range(-1, 3)
        from dc in Enumerable.Range(-1, 3)
        where (dc != 0 || dr != 0) && c + dc >= 0 && r + dr >= 0 && c + dc <= land.Columns && r + dr <= land.Rows
        select (c + dc, r + dr);
}
