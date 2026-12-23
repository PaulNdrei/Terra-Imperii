using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Paths;

namespace Terra.Sim.Work;

/// <summary>Gives the next action to each person who has none. It leaves a person under direct control alone.</summary>
public sealed class PlanSystem(Ways ways) : ISystem
{
    private readonly TreeMap _trees = new();

    public void Tick(World world)
    {
        Planner? planner = null;
        foreach (var (person, citizen) in world.All<Citizen>())
        {
            if (!world.Has<Doing>(person) && !world.Has<Controlled>(person))
            {
                planner ??= new(world, ways, _trees);
                planner.Next(person, citizen);
            }
        }
    }
}

/// <summary>The plan of one tick.</summary>
internal sealed class Planner
{
    private readonly World _world;
    private readonly Ways _ways;
    private readonly Ledger _ledger;
    private readonly OwnWork _own;
    private TaskBoard? _board;

    public Planner(World world, Ways ways, TreeMap trees)
    {
        (_world, _ways, _ledger) = (world, ways, new(world));
        _own = new(world, ways, _ledger, trees);
    }

    private TaskBoard Board => _board ??= new(_world, _ways, _ledger);

    public void Next(Entity person, Citizen citizen)
    {
        // An errand can end at once, for example when another person was faster. Then the person looks again.
        for (var i = 0; i < 4; i++)
        {
            if (!_world.TryGet<Errand>(person, out var errand))
            {
                if (!Body.IsAdult(citizen, _world.Now) || Choose(person) is not { } chosen)
                {
                    break;
                }
                _world.Set(person, errand = chosen);
            }
            if (ErrandSteps.Next(_world, _ways, person, errand) is { } act
                && ActionRules.Start(_world, person, act) == Refusal.None)
            {
                return;
            }
            _world.Remove<Errand>(person);
        }
        Leisure.Start(_world, _ways, person);
    }

    private Errand? Choose(Entity person)
    {
        var at = _world.Get<Position>(person);
        var here = Terrain.Cell.Of(at);
        var hands = _world.Get<Hands>(person);
        var hasJob = _world.TryGet<Job>(person, out var job);
        if (hands.Load == Goods.Good.None && hands.ToolHome != 0 && hands.ToolHome != job?.Workplace)
        {
            // Each tool goes back to its own workplace before the next job.
            return Bring(Goods.Good.Tool, hands, here, job);
        }
        var own = hasJob ? _own.Find(person, job!) : null;
        if (hands.Load != Goods.Good.None)
        {
            // A farmer fills the hands before the way back.
            return own?.Kind == ErrandKind.Harvest ? own : Bring(hands.Load, hands, here, job);
        }
        if (own != null)
        {
            return own;
        }
        return hands.HasTool ? Bring(Goods.Good.Tool, hands, here, job) : Board.Best(person, at, job);
    }

    // The goods in the hands go to the own workplace, to a place that needs them, to a store, or to the ground.
    private Errand Bring(Goods.Good good, Hands hands, Terrain.Cell here, Job? job)
    {
        var place = good == Goods.Good.Tool && hands.ToolHome != 0 ? hands.ToolHome : job?.Workplace ?? 0;
        var into = _world.TryGet<Building>(new(place), out var building)
            && (good == Goods.Good.Tool || building.Kind.Gathers == good)
            && Storage.Room(_world, new(place), good) > 0
            && _ways.CanReach(_world, here, building.Entrance)
                ? new Entity(place)
                : Board.PlaceFor(good, here) ?? default;
        var errand = new Errand(ErrandKind.Haul, into.Id, 0, good, hands.Holds(good));
        _ledger.Add(errand, hands);
        return errand;
    }
}
