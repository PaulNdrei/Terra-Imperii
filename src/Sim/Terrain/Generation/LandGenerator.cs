using Terra.Sim.Core;

namespace Terra.Sim.Terrain.Generation;

/// <summary>Runs the stages in order, and puts the land, the stone and the trees in the world.</summary>
internal static class LandGenerator
{
    public static void Fill(World world, ulong seed)
    {
        var draft = new LandDraft();
        var noise = new FixedNoise(seed);
        HeightStage.Run(draft, noise);
        RiverCarver.Run(draft, RiverRoute.Find(draft, noise));
        FieldStage.Run(draft, noise);
        RiverWater.Settle(draft);
        var quarry = StoneStage.Run(draft, noise);
        var start = StartSite.Find(draft);

        var land = new Land(LandDraft.Columns, LandDraft.Rows, start, draft.Height, draft.Water, draft.Ground, draft.Fresh);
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
