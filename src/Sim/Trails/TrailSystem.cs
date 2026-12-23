using Terra.Sim.Actions;
using Terra.Sim.Core;
using Terra.Sim.History;
using Terra.Sim.Terrain;

namespace Terra.Sim.Trails;

/// <summary>
/// The feet of the people wear the grass, and the grass grows back. It looks at the walkers once in a second, which is
/// about the time that a cell takes, and the patches heal in turns.
/// </summary>
public sealed class TrailSystem : ISystem
{
    private const int Look = World.TicksPerSecond;
    private const int Moment = 7;

    /// <summary>What one look at a walker adds to the cell.</summary>
    internal const int Step = 18;

    // Each patch heals once in this number of looks: ten times in a day.
    private const int Turns = 60;

    // One part of this is gone after each turn. So the wear stays low where few people walk, however long they do it,
    // and a path that nobody uses is grass again after about a year.
    private const int Part = 14;

    public void Tick(World world)
    {
        if (world.Now % Look != Moment)
        {
            return;
        }
        var patches = WornGround.Of(world).Patches;
        var turn = world.Now / Look % Turns;
        var changed = patches.Where(patch => patch.Number % Turns == turn).ToDictionary(patch => patch.Number, Healed);
        foreach (var (person, doing) in world.All<Doing>())
        {
            if (doing.Act.Deed is not (Deed.Walk or Deed.Stride))
            {
                continue;
            }
            var cell = Cell.Of(world.Get<Position>(person));
            var number = WornPatch.NumberOf(cell);
            if (!changed.TryGetValue(number, out var wear))
            {
                changed[number] = wear = Array.Find(patches, patch => patch.Number == number) is { } old
                    ? [.. old.Wear]
                    : new int[WornPatch.Side * WornPatch.Side];
            }
            ref var worn = ref wear[WornPatch.PlaceOf(cell)];
            worn = Math.Min(WornGround.Most, worn + Step);
        }
        if (changed.Count > 0)
        {
            world.Set(CityHistory.Keeper(world), new WornGround(
            [
                .. patches.Where(patch => !changed.ContainsKey(patch.Number))
                    .Concat(changed.Where(item => item.Value.Any(worn => worn > 0)).Select(item => new WornPatch(item.Key, item.Value)))
                    .OrderBy(patch => patch.Number),
            ]));
        }
    }

    private static int[] Healed(WornPatch patch) => [.. patch.Wear.Select(worn => worn - ((worn + Part - 1) / Part))];
}
