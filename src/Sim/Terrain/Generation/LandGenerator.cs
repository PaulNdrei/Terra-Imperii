using Terra.Sim.Core;
using Terra.Sim.Terrain.Maps;

namespace Terra.Sim.Terrain.Generation;

/// <summary>Runs the stages in order, and puts the land, the stone and the trees in the world.</summary>
internal static class LandGenerator
{
    public static void Fill(World world, ulong seed)
    {
        var draft = new LandDraft();
        var noise = new FixedNoise(seed);
        HeightStage.Run(draft, noise);
        Finish(world, draft, noise, RiverRoute.Find(draft, noise));
    }

    /// <summary>The land of a real place. Its file gives the heights, the river and the plants.</summary>
    public static void Fill(World world, RealMap map)
    {
        var noise = new FixedNoise(map.Seed);
        Finish(world, RealStage.Run(map, noise), noise, map.River);
    }

    private static void Finish(World world, LandDraft draft, FixedNoise noise, List<(int X, int Z)> river)
    {
        RiverCarver.Run(draft, river);
        FieldStage.Run(draft, noise);
        RiverWater.Settle(draft);
        var quarry = StoneStage.Run(draft, noise);
        var start = StartSite.Find(draft);

        var land = new Land(draft.Columns, draft.Rows, start, draft.Height, draft.Water, draft.Ground, draft.Fresh);
        world.Set(world.Create(), land);
        var reach = new Reach(land);
        var number = 0;
        foreach (var (x, z) in StoneStage.Rocks(draft, noise, quarry, reach))
        {
            var entity = world.Create();
            world.Set(entity, new Position(x, z));
            world.Set(entity, new StoneOutcrop(700 + noise.Below(601, 50, number, 0), noise.Below(360, 51, number, 0)));
            number++;
        }
        foreach (var (at, tree) in ForestStage.Grow(draft, noise, start).Where(item => reach.Beside(item.At.X, item.At.Z)))
        {
            var entity = world.Create();
            world.Set(entity, at);
            world.Set(entity, tree);
        }
    }
}
