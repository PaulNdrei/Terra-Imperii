using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Work;

namespace Terra.Play.Time;

/// <summary>
/// The workplaces with a burning fire. It burns while one of the workers is awake in the building, so nobody wastes wood.
/// The fire of a temple never goes out.
/// </summary>
public static class WorkFires
{
    public static HashSet<int> Lit(World world)
    {
        HashSet<int> places = [.. world.All<Building>().Where(item => item.Component.Type == BuildingType.Temple).Select(item => item.Entity.Id)];
        foreach (var (person, job) in world.All<Job>())
        {
            if (!places.Contains(job.Workplace)
                && !(world.TryGet<Doing>(person, out var doing) && doing.Act.Deed == Deed.Sleep)
                && world.TryGet<Position>(person, out var place) && Reach.Inside(world, place, new(job.Workplace)))
            {
                places.Add(job.Workplace);
            }
        }
        places.RemoveWhere(id => !world.Has<Building>(new(id)) || !Storage.IsReady(world, new(id)));
        return places;
    }
}
