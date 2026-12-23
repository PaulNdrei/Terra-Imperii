using Terra.Sim.Actions;
using Terra.Sim.Core;
using Terra.Sim.Orders;
using Terra.Sim.Paths;
using Terra.Sim.Work;

namespace Terra.Sim;

public static class GameRules
{
    /// <summary>All systems of one world, in the order in which they run. Each world needs its own list.</summary>
    public static IReadOnlyList<ISystem> Systems()
    {
        var ways = new Ways();
        return [new OrderSystem(), new HireSystem(), new PlanSystem(ways), new ActionSystem(ways)];
    }
}
