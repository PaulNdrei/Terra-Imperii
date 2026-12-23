using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;
using Terra.Sim.Work;

namespace Terra.Sim.Combat;

/// <summary>The person runs home. No automatic fighter hunts somebody who runs.</summary>
public sealed record Flight(long Since);

/// <summary>People are afraid of wounds, and nobody wants to stand alone. So most fights end before all are dead.</summary>
internal static class Fear
{
    private const int LeastHealth = 380;

    /// <summary>With so many enemies for each friend near, a fighter runs.</summary>
    private const int TooMany = 3;

    /// <summary>From the start, the person needs this time to become calm, also when home is near.</summary>
    private const int Shaking = 30 * World.TicksPerSecond;
    private const int Longest = 180 * World.TicksPerSecond;

    /// <summary>A trained person stays longer.</summary>
    public static bool IsAfraid(World world, Entity person, int friends, int enemies) =>
        world.Get<Needs>(person).Health < LeastHealth - (Fighting.Level(world, person) / 8)
        || (enemies >= TooMany && enemies >= TooMany * friends);

    public static void Run(World world, Entity person)
    {
        world.Remove<Duty>(person);
        world.Remove<Errand>(person);
        world.Remove<Stay>(person);
        if (!Fighting.IsBusy(world, person))
        {
            world.Remove<Doing>(person);
        }
        // A messenger tells at home what happened, and does not go back to the talk.
        if (world.TryGet<Journey>(person, out var journey) && journey.Stage != Stage.Return)
        {
            world.Set(person, journey with { Stage = Stage.Return, Since = world.Now });
        }
        if (!world.Has<Flight>(person))
        {
            world.Set(person, new Flight(world.Now));
        }
    }

    /// <summary>The next step of the way home. The fear ends there, or when the way takes too long.</summary>
    public static void Step(World world, Ways ways, Entity person, Flight flight)
    {
        var time = world.Now - flight.Since;
        if (world.Has<Controlled>(person) || time > Longest)
        {
            world.Remove<Flight>(person);
            return;
        }
        if (world.Has<Doing>(person) || Fighting.IsBusy(world, person))
        {
            return;
        }
        var home = world.TryGet<Resident>(person, out var resident) ? new Entity(resident.Home) : default;
        var at = world.Get<Position>(person);
        Act? act;
        if (home != default && world.Has<Building>(home))
        {
            act = Reach.Inside(world, at, home) ? null : ErrandSteps.GoTo(world, ways, person, home) ?? Act.Enter(home);
        }
        else
        {
            var middle = Ownership.Middle(world, Ownership.Of(world, person));
            act = Reach.Near(at, middle, 2 * Land.CellSize) || !ways.CanReach(world, Cell.Of(at), Cell.Of(middle)) ? null : Act.WalkTo(middle);
        }
        if (act == null && time < Shaking)
        {
            act = Act.Wait((int)(Shaking - time));
        }
        if (act == null || ActionRules.Start(world, person, act) != Refusal.None)
        {
            world.Remove<Flight>(person);
        }
    }
}
