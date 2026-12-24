using Terra.Sim.Actions;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Homes;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;
using Terra.Sim.Work;

namespace Terra.Sim.Living;

/// <summary>
/// Decides if a person eats and drinks before a long walk to work. Else the hunger calls the person back at the door of a
/// far quarry, and a day of walks gives no stone.
/// </summary>
internal sealed class WalkPlan(World world, Ways ways, Springs springs, NeedPlan needs)
{
    /// <summary>In cells. Who works nearer than this comes back for a meal in less than half a minute.</summary>
    private const int NearWork = 30;

    /// <summary>The work that is worth a long walk: half of the daylight.</summary>
    private const int GoodWork = Clock.NightStart / 2;

    // Who has more goes. Without a limit, a person would eat again and again before a way that is too long for one stomach.
    private const int EnoughFood = 700;
    private const int EnoughWater = 800;

    /// <summary>
    /// In hundredths of a day, with the meals that people already ate. With less food, a city keeps its last bread for
    /// those who are hungry now.
    /// </summary>
    private const int LastFood = 200;

    private enum Lasts : byte
    {
        /// <summary>The person would turn back at the door.</summary>
        ForTheWay,
        ForSomeWork,
        ForGoodWork,
    }

    /// <summary>The errand for the body that comes before this new work, or null when the person can go.</summary>
    public Errand? Before(Entity person, Errand work)
    {
        if (!world.TryGet<Needs>(person, out var body) || (body.Food >= EnoughFood && body.Water >= EnoughWater))
        {
            return null;
        }
        var here = Cell.Of(world.Get<Position>(person));
        var place = new Entity(work.From != 0 ? work.From : work.To);
        if (!world.Has<Position>(place))
        {
            return null;
        }
        var goal = Reach.Goal(world, place);
        if (Math.Max(Math.Abs(goal.C - here.C), Math.Abs(goal.R - here.R)) < NearWork || WayTime.Ticks(world, ways, person, here, goal) is not { } way)
        {
            return null;
        }
        // A carrier only has to arrive, because full hands go home before the meal.
        var stay = work.Kind == ErrandKind.Haul ? 0 : Math.Clamp(Clock.NightStart - Clock.TimeOfDay(world.Now) - way, 0, GoodWork);
        var city = Ownership.Of(world, person);
        var water = body.Water >= EnoughWater ? Lasts.ForGoodWork : Look(body.Water, NeedSystem.Thirst, way, stay);
        if (water != Lasts.ForGoodWork && springs.Nearest(world, here, city) is { } spring && IsWorth(water, person, here, spring.At, way))
        {
            return new(ErrandKind.Drink, spring.Well.Id);
        }
        var food = body.Food >= EnoughFood ? Lasts.ForGoodWork : Look(body.Food, NeedSystem.Hunger, way, stay);
        return food != Lasts.ForGoodWork && Pantry.FoodDays(world, 0, city) >= LastFood && needs.Meal(person) is { From: not 0 } meal
            && IsWorth(food, person, here, Reach.Goal(world, new(meal.From)), way)
                ? needs.Promise(person, meal)
                : null;
    }

    private static Lasts Look(int need, int perTurn, long way, long stay)
    {
        long After(long ticks) => need - (ticks * perTurn / NeedSystem.Interval);
        return After(way + (stay / 4)) < Needs.Low ? Lasts.ForTheWay
            : After(way + stay) < Needs.Low ? Lasts.ForSomeWork
            : Lasts.ForGoodWork;
    }

    // Who can work for a while first does not walk a longer way to the food than to the work.
    private bool IsWorth(Lasts lasts, Entity person, Cell here, Cell remedy, long way) =>
        lasts == Lasts.ForTheWay || WayTime.Ticks(world, ways, person, here, remedy) < way;
}
