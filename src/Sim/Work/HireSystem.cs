using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Combat;
using Terra.Sim.Core;
using Terra.Sim.Terrain;

namespace Terra.Sim.Work;

/// <summary>
/// Free adults take the open jobs near them. The workplace with the fewest people goes first, so that none starves.
/// One adult in four stays free: these people carry and build.
/// </summary>
public sealed class HireSystem : ISystem
{
    private const int Interval = 10;
    private const int FreeShare = 4;

    public void Tick(World world)
    {
        if (world.Now % Interval != 0)
        {
            return;
        }
        foreach (var (person, job) in world.All<Job>())
        {
            if (!world.Has<Building>(new(job.Workplace)) || world.Has<Demolition>(new(job.Workplace)))
            {
                world.Remove<Job>(person);
            }
        }
        foreach (var city in Ownership.Cities(world))
        {
            Hire(world, city);
        }
    }

    private static void Hire(World world, int city)
    {
        var adults = 0;
        List<(Entity Person, Position At)> free = [];
        foreach (var (person, citizen) in Ownership.All<Citizen>(world, city))
        {
            if (!Body.IsAdult(citizen, world.Now) || world.Has<Families.Leaving>(person))
            {
                continue;
            }
            adults++;
            if (!world.Has<Job>(person) && !world.Has<Controlled>(person) && !world.Has<Duty>(person))
            {
                free.Add((person, world.Get<Position>(person)));
            }
        }
        var open = free.Count - ((adults + FreeShare - 1) / FreeShare);
        if (open > 0)
        {
            Fill(world, city, free, open);
        }
        else
        {
            Balance(world, city);
        }
    }

    /// <summary>The people who work in the building.</summary>
    public static IReadOnlyList<Entity> Workers(World world, Entity workplace) =>
        [.. world.All<Job>().Where(item => item.Component.Workplace == workplace.Id).Select(item => item.Entity)];

    // With too few people, a workplace with two people more than another one gives one away. Else a new quarry waits
    // for ever while three people cut wood. A job from the player stays, and also the job of a
    // person whom the player leads now.
    private static void Balance(World world, int city)
    {
        List<Entity> workplaces = [];
        foreach (var (entity, building) in Ownership.All<Building>(world, city))
        {
            if (building.Kind.Jobs > 0 && Storage.IsReady(world, entity))
            {
                workplaces.Add(entity);
            }
        }
        if (workplaces.Count == 0)
        {
            return;
        }
        var workers = workplaces.ToDictionary(place => place.Id, _ => new List<Entity>());
        foreach (var (person, job) in world.All<Job>())
        {
            if (workers.TryGetValue(job.Workplace, out var all))
            {
                all.Add(person);
            }
        }
        var least = workplaces
            .Where(place => workers[place.Id].Count < world.Get<Building>(place).Kind.Jobs)
            .OrderBy(place => workers[place.Id].Count).ThenBy(place => place.Id).FirstOrDefault();
        var most = workplaces.OrderByDescending(place => workers[place.Id].Count).ThenBy(place => place.Id).First();
        if (least == default || workers[most.Id].Count - workers[least.Id].Count < 2)
        {
            return;
        }
        var mover = workers[most.Id].LastOrDefault(person => !world.Get<Job>(person).ByOrder && !world.Has<Controlled>(person));
        if (mover != default)
        {
            world.Set(mover, new Job(least.Id, false));
        }
    }

    private static void Fill(World world, int city, List<(Entity Person, Position At)> free, int open)
    {
        var workers = new Dictionary<int, int>();
        foreach (var (_, job) in world.All<Job>())
        {
            workers[job.Workplace] = workers.GetValueOrDefault(job.Workplace) + 1;
        }
        // The first job of each workplace, then the second one of each, and so on.
        var openings =
            from item in Ownership.All<Building>(world, city)
            where item.Component.Kind.Jobs > 0 && Storage.IsReady(world, item.Entity)
            let taken = workers.GetValueOrDefault(item.Entity.Id)
            from place in Enumerable.Range(taken, Math.Max(0, item.Component.Kind.Jobs - taken))
            orderby place, item.Entity.Id
            select item;
        foreach (var (workplace, building) in openings.Take(open).ToArray())
        {
            var middle = building.Middle;
            var nearest = 0;
            for (var i = 1; i < free.Count; i++)
            {
                if (Apart(free[i].At, middle) < Apart(free[nearest].At, middle))
                {
                    nearest = i;
                }
            }
            world.Set(free[nearest].Person, new Job(workplace.Id, false));
            free.RemoveAt(nearest);
        }
    }

    private static int Apart(Position a, Position b) =>
        (Math.Abs(a.X - b.X) + Math.Abs(a.Z - b.Z)) / Land.CellSize;
}
