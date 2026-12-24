using Terra.Sim.Borders;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Farming;
using Terra.Sim.Forests;
using Terra.Sim.Goods;
using Terra.Sim.Herding;
using Terra.Sim.History;
using Terra.Sim.Knowledge;
using Terra.Sim.Lives;
using Terra.Sim.Living;
using Terra.Sim.Pastimes;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;
using Terra.Sim.Work;

namespace Terra.Sim.Actions;

/// <summary>
/// Moves each action forward by one tick. It does not know who chose the action.
/// An action that is no longer possible ends with no effect, and the person is free again.
/// </summary>
public sealed class ActionSystem(Ways ways) : ISystem
{
    private readonly Territory _territory = new();

    // Long enough to see that the person obeys, and short enough that nobody is lost for the work.
    internal const int StayTicks = 60 * World.TicksPerSecond;

    public void Tick(World world)
    {
        foreach (var (person, doing) in world.All<Doing>())
        {
            var act = doing.Act;
            if (act is { Deed: Deed.Play, Place: { } middle })
            {
                Game.Run(world, person, middle, doing.Until - world.Now);
            }
            var goesOn = act.Deed switch
            {
                Deed.Walk => Walk(world, person, act),
                Deed.Stride => Stride.Go(world, ways, person, act.Place!, world.Has<Controlled>(person)),
                Deed.Enter => Enter(world, person, act),
                _ when doing.Until > 0 => world.Now < doing.Until || Finish(world, person, act),
                _ => Labor(world, person, act),
            };
            if (!goesOn)
            {
                Stop(world, person, doing);
                Remain(world, person);
            }
        }
    }

    /// <summary>Ends the action. The person keeps the practice.</summary>
    internal static void Stop(World world, Entity person, Doing doing)
    {
        world.Remove<Doing>(person);
        Practice(world, person, doing);
    }

    private static void Remain(World world, Entity person)
    {
        if (!world.TryGet<Stay>(person, out var stay))
        {
            return;
        }
        world.Remove<Stay>(person);
        if (stay.Until == 0 && ActionRules.Start(world, person, Act.Wait(StayTicks)) == Refusal.None)
        {
            world.Set(person, new Stay(world.Now + StayTicks));
        }
    }

    private static void Practice(World world, Entity person, Doing doing)
    {
        var skill = ActionRules.SkillOf(world, doing.Act);
        if (skill != Skill.None)
        {
            var ticks = (int)(world.Now - doing.Since);
            world.Set(person, world.Get<Skills>(person).After(skill, ticks));
            Discovery.Practice(world, person, skill, ticks);
            LifeBook.Worked(world, person, skill, doing.Act);
        }
    }

    // The end of an action with a fixed time. It checks again: another person can have been faster.
    private bool Finish(World world, Entity person, Act act)
    {
        if (act.Deed == Deed.Wait || ActionRules.Check(world, person, act) != Refusal.None)
        {
            return false;
        }
        var target = new Entity(act.Target);
        var hands = world.Get<Hands>(person);
        switch (act.Deed)
        {
            case Deed.Take:
                var taken = ActionRules.Units(world, person, act);
                GoodsLog.Take(world, target, Ownership.Of(world, person), act.Good, taken);
                if (world.Has<Pile>(target))
                {
                    Piles.Take(world, target, taken);
                }
                else
                {
                    Storage.Change(world, target, act.Good, -taken);
                }
                var isWorkplace = world.TryGet<Building>(target, out var place) && place.Kind.NeedsTool;
                hands = hands.With(act.Good, taken);
                world.Set(person, act.Good == Good.Tool && isWorkplace ? hands with { ToolHome = target.Id } : hands);
                break;
            case Deed.Put:
                var put = ActionRules.Units(world, person, act);
                if (act.Target == 0)
                {
                    var heir = JourneySteps.OwnerOfDrop(world, person);
                    Piles.Drop(world, Reach.Ground(world, world.Get<Position>(person)), act.Good, put, heir);
                    GoodsLog.Pass(world, Ownership.Of(world, person), heir, act.Good, put);
                }
                else
                {
                    Storage.Change(world, target, act.Good, put);
                    GoodsLog.Put(world, Ownership.Of(world, person), target, act.Good, put);
                }
                world.Set(person, hands.With(act.Good, -put));
                break;
            case Deed.Sow:
                world.Set(target, world.Get<Plot>(target).Sow(world.Now));
                break;
            case Deed.Harvest:
                var plot = world.Get<Plot>(target);
                var crop = plot.Crop(world);
                world.Set(target, plot.Clear());
                world.Set(person, hands.With(crop, 1));
                GoodsLog.Make(world, Ownership.Of(world, person), crop, 1);
                break;
            case Deed.Learn or Deed.Train:
                // One lesson or one drill, and then the person looks for other work.
                world.Remove<Errand>(person);
                break;
            case Deed.Mourn:
                Graves.Leave(world, person, act.Target);
                break;
            case Deed.Sleep when world.Has<Controlled>(person) && world.Get<Needs>(person).Sleep < Needs.Full:
                // The player lies down once and not for each turn. A step ends it.
                world.Set(person, world.Get<Doing>(person) with { Until = world.Now + NeedRules.Ticks(act) });
                return true;
            case >= Deed.Browse:
                PastimeRules.Finish(world, ways, person, act);
                break;
            case >= Deed.Eat:
                NeedRules.Finish(world, person, act);
                break;
        }
        return false;
    }

    // Work whose end depends on the thing: a tree, a site or a batch.
    private bool Labor(World world, Entity person, Act act)
    {
        if (ActionRules.Check(world, person, act) != Refusal.None)
        {
            return false;
        }
        var target = new Entity(act.Target);
        var work = ActionRules.Work(world, person, act);
        if (act.Deed == Deed.Build)
        {
            Construction.Build(world, target, work);
            return Construction.CanBuild(world, target);
        }
        if (act.Deed == Deed.Demolish)
        {
            return !Demolishing.Work(world, target, work);
        }
        var done = work + (world.TryGet<WorkDone>(target, out var before) ? before.Amount : 0);
        var needed = world.TryGet<Tree>(target, out var tree)
            ? Timber.Work(tree)
            : world.Get<Building>(target).Kind.Recipe!.Work;
        if (done < needed)
        {
            world.Set(target, new WorkDone(done));
            return true;
        }
        if (tree != null)
        {
            var place = world.Get<Position>(target);
            var city = Ownership.Of(world, person);
            if (_territory.At(world, Cell.Of(place)) is { } host && host != city && !world.Has<Felling>(target))
            {
                Grievances.CutTree(world, host, city, place);
            }
            Fells.Start(world, target, world.Get<Position>(person), city);
            return false;
        }
        world.Remove<WorkDone>(target);
        var recipe = world.Get<Building>(target).Kind.Recipe!;
        var made = act.Deed == Deed.Shear ? Flocks.Shear(world, target) : Gains.Batch(world, Ownership.Of(world, target), recipe);
        world.Set(target, new Stock(world.Get<Stock>(target).Held.Minus(recipe.In).With(recipe.Out, made)));
        GoodsLog.Use(world, Ownership.Of(world, target), recipe.In);
        GoodsLog.Make(world, Ownership.Of(world, target), recipe.Out, made);
        if (act.Deed == Deed.Teach)
        {
            Schools.EndLesson(world, target, person);
        }
        return false;
    }

    private static bool Enter(World world, Entity person, Act act)
    {
        if (ActionRules.Check(world, person, act) != Refusal.None)
        {
            return false;
        }
        var building = world.Get<Building>(new(act.Target));
        if (building.Covers(Cell.Of(world.Get<Position>(person))))
        {
            return !Step(world, person, Reach.Spot(building, person), CostMap.Flat);
        }
        // Through the door, not through the wall.
        Step(world, person, building.Door.Center, CostMap.Flat);
        return true;
    }

    private bool Walk(World world, Entity person, Act act)
    {
        var target = new Entity(act.Target);
        if (ActionRules.Check(world, person, act) != Refusal.None)
        {
            return false;
        }
        var from = world.Get<Position>(person);
        var isBuilding = world.Has<Building>(target);
        if (act.Target != 0 && !isBuilding && Reach.Near(from, world.Get<Position>(target), Reach.Arm - 400))
        {
            return false;
        }
        var goal = act.Target == 0 ? Cell.Of(act.Place!) : Reach.Goal(world, target);
        var here = Cell.Of(from);
        if (!ways.CanReach(world, here, goal))
        {
            return false;
        }
        var cost = Math.Max(CostMap.Flat / 2, ways.Cost(world, here) is 0 ? CostMap.Flat : ways.Cost(world, here));
        if (here == goal)
        {
            var end = act.Target == 0 ? act.Place! : isBuilding || goal != Cell.Of(world.Get<Position>(target)) ? Reach.Spot(goal, person) : world.Get<Position>(target);
            return !Step(world, person, end, cost);
        }
        var next = ways.Next(world, person, here, goal);
        Step(world, person, ways.Cost(world, next) == 0 ? next.Center : ways.IsAlongFloor(world, here, next) ? Reach.Lane(here, next, person) : Reach.Spot(next, person), cost);
        return true;
    }

    /// <summary>One step in a straight line. It is true at the end of the line.</summary>
    private static bool Step(World world, Entity person, Position to, int cost)
    {
        var from = world.Get<Position>(person);
        var pace = Body.Pace(world.Get<Citizen>(person), world.Get<Hands>(person), world.Now) * CostMap.Flat / cost;
        long dx = to.X - from.X;
        long dz = to.Z - from.Z;
        var length = WholeMath.Root((dx * dx) + (dz * dz));
        if (length <= pace)
        {
            world.Set(person, to);
            return true;
        }
        world.Set(person, new Position(from.X + (int)(dx * pace / length), from.Z + (int)(dz * pace / length)));
        return false;
    }
}
