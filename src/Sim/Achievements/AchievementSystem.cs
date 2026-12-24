using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;

namespace Terra.Sim.Achievements;

/// <summary>Looks at the city every 10 seconds and gives the achievements that it deserves. It never takes one away.</summary>
public sealed class AchievementSystem : ISystem
{
    /// <summary>The ticks between two looks.</summary>
    public const int Interval = 100;

    // The notices look at another tick, so no tick has the work of both.
    private const int Turn = 75;

    public void Tick(World world)
    {
        // A city with nobody gets nothing.
        if (world.Now % Interval != Turn || Ownership.All<Citizen>(world, Ownership.FirstCity).Count == 0)
        {
            return;
        }
        KeepSafeTime(world);
        var known = world.All<Earned>().Select(item => item.Component.Achievement).ToArray();
        var people = Culture.PeopleOf(world);
        foreach (var kind in AchievementKinds.All)
        {
            if (!known.Contains(kind.Achievement) && kind.IsFor(people) && kind.Look(world).IsDone)
            {
                world.Set(world.Create(), new Earned(kind.Achievement, world.Now));
            }
        }
        foreach (var branch in Enum.GetValues<Branch>())
        {
            if (!world.All<Won>().Any(item => item.Component.Branch == branch) && AchievementKinds.Of(world, branch).All(kind => Earned.Has(world, kind.Achievement)))
            {
                world.Set(world.Create(), new Won(branch, world.Now));
            }
        }
    }

    // The safe time begins again with each death that good care prevents. A city from an old save that had such a death
    // begins now, because nobody knows when it was.
    private static void KeepSafeTime(World world)
    {
        var losses = AchievementKinds.Losses(world);
        if (world.All<SafeTime>() is [var item, ..])
        {
            if (item.Component.Losses != losses)
            {
                world.Set(item.Entity, new SafeTime(world.Now, losses));
            }
            return;
        }
        world.Set(world.Create(), new SafeTime(losses == 0 ? 0 : world.Now, losses));
    }
}
