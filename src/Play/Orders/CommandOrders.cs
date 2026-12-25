using Terra.Play.Selections;
using Terra.Sim.Actions;
using Terra.Sim.Citizens;
using Terra.Sim.Combat;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Lives;
using Terra.Sim.Orders;
using Terra.Sim.Work;

namespace Terra.Play.Orders;

/// <summary>The orders of a button that needs no more clicks.</summary>
public static class CommandOrders
{
    /// <summary>All of them have the mark, so the button takes it away.</summary>
    public static bool IsRemembered(World world, IReadOnlyList<int> selected) =>
        selected.Count > 0 && selected.All(id => world.Has<Remembered>(new(id)) || !Kind.Of(world, id).IsPerson);

    public static IReadOnlyList<Order> Of(World world, Command command, IReadOnlyList<int> selected) => command switch
    {
        Command.Remember => [.. selected.Where(id => Kind.Of(world, id).IsPerson).Select(id => new Remember(id, !IsRemembered(world, selected)))],
        Command.LeaveJob =>
        [
            .. selected.Where(id => world.Has<Duty>(new(id))).Select(id => new EndDuty(id)),
            .. selected.Where(id => world.Has<Job>(new(id))).Select(id => new LeaveJob(id)),
        ],
        Command.Hold => FightClick.Hold(world, selected.Where(id => Kind.Of(world, id) is { Thing: Thing.Adult, IsForeign: false })),
        Command.CancelSite => [.. selected.Where(id => Kind.Of(world, id).Thing == Thing.Site).Select(id => new CancelSite(id))],
        Command.KeepBuilding => [.. selected.Where(id => Kind.Of(world, id).Thing == Thing.Demolition).Select(id => new CancelSite(id))],
        Command.Demolish => [.. selected.Where(id => Kind.Of(world, id).Thing == Thing.Building).Select(id => new Demolish(id))],
        Command.PutDown =>
        [
            .. from id in selected
               where world.TryGet<Hands>(new(id), out var hands) && hands.Load != Good.None
               let load = world.Get<Hands>(new(id))
               select new Perform(id, Act.Drop(load.Load, load.Amount)),
        ],
        _ => [],
    };
}
