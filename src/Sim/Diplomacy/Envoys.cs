using Terra.Sim.Actions;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Living;
using Terra.Sim.Work;

namespace Terra.Sim.Diplomacy;

/// <summary>Finds the person who goes.</summary>
internal static class Envoys
{
    /// <summary>A healthy, rested adult with free hands goes. It is false when nobody can go now.</summary>
    public static bool Send(World world, int city, Journey journey)
    {
        // A hungry city has only hungry messengers.
        var food = journey.Purpose == Purpose.AskForFood ? 250 : 500;
        (Entity Person, bool HasJob)? best = null;
        foreach (var (person, needs) in Ownership.All<Needs>(world, city))
        {
            var citizen = world.Get<Citizen>(person);
            if (needs.Food < food || needs is not { Water: >= 650, Sleep: >= 450, Health: >= 700 } || !Body.IsAdult(citizen, world.Now)
                || Body.MostWeight(citizen, world.Now) < 40 || world.Get<Hands>(person) != Hands.Empty || world.Has<Journey>(person)
                || world.Has<Families.Leaving>(person) || world.Has<Controlled>(person))
            {
                continue;
            }
            var hasJob = world.Has<Job>(person);
            if (best is null || (best.Value.HasJob && !hasJob))
            {
                best = (person, hasJob);
            }
        }
        if (best is not { } chosen)
        {
            return false;
        }
        world.Remove<Errand>(chosen.Person);
        world.Remove<Doing>(chosen.Person);
        world.Remove<Stay>(chosen.Person);
        world.Set(chosen.Person, journey);
        return true;
    }
}
