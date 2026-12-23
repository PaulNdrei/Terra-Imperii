using Terra.Sim.Actions;
using Terra.Sim.Citizens;
using Terra.Sim.Combat;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Families;

namespace Terra.Sim.Work;

/// <summary>Who has no workplace, and who does nothing useful. The top bar and the history count the same people.</summary>
public static class Idleness
{
    /// <summary>An adult with no workplace and no military job. Such people carry and build.</summary>
    public static bool IsFree(World world, Entity person) => IsAdult(world, person) && !world.Has<Job>(person) && !world.Has<Duty>(person);

    /// <summary>An adult who does nothing useful at this moment.</summary>
    public static bool IsIdle(World world, Entity person) =>
        IsAdult(world, person) && !world.Has<Errand>(person) && !world.Has<Controlled>(person) && !world.Has<Stay>(person)
        && !world.Has<Journey>(person) && !world.Has<Duty>(person) && !HasTask(world, person);

    // Who leaves for ever takes no order any more.
    private static bool IsAdult(World world, Entity person) => Body.IsAdult(world.Get<Citizen>(person), world.Now) && !world.Has<Leaving>(person);

    // A walk by an order has no errand, but the person does what the player asked.
    private static bool HasTask(World world, Entity person) =>
        world.TryGet<Doing>(person, out var doing) && doing.Act.Deed is not (Deed.Wait or Deed.Walk);
}
