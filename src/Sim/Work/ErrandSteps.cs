using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;

namespace Terra.Sim.Work;

/// <summary>Turns an errand into small actions, one after another.</summary>
internal static class ErrandSteps
{
    /// <summary>The next action, or null when the errand is done or no longer possible.</summary>
    public static Act? Next(World world, Ways ways, Entity person, Errand errand)
    {
        var hands = world.Get<Hands>(person);
        if (errand.Kind == ErrandKind.Haul)
        {
            return Haul(world, ways, person, errand, hands);
        }
        var target = new Entity(errand.To);
        if (!world.Has<Position>(target))
        {
            return null;
        }
        if (Tool(world, ways, person, errand, hands) is { } tool)
        {
            return tool;
        }
        var isInside = errand.Kind is not (ErrandKind.Build or ErrandKind.Craft)
            || Reach.Inside(world, world.Get<Position>(person), target);
        return GoTo(world, ways, person, target)
            ?? (isInside ? Act.Work(DeedOf(world, errand), target) : Act.Enter(target));
    }

    private static Act? Haul(World world, Ways ways, Entity person, Errand errand, Hands hands)
    {
        var held = hands.Holds(errand.Good);
        if (held > 0)
        {
            if (errand.From != 0)
            {
                // From now on, the goods are only in the hands.
                world.Set(person, errand with { From = 0, Amount = held });
            }
            return errand.To == 0
                ? Act.Drop(errand.Good, held)
                : GoTo(world, ways, person, new(errand.To)) ?? Act.Put(new(errand.To), errand.Good, held);
        }
        return errand.From == 0
            ? null
            : GoTo(world, ways, person, new(errand.From)) ?? Act.Take(new(errand.From), errand.Good, errand.Amount);
    }

    // The tool of the workplace, if the work needs one and it is there.
    private static Act? Tool(World world, Ways ways, Entity person, Errand errand, Hands hands)
    {
        if (errand.Kind == ErrandKind.Build || hands.HasTool || hands.Free == 0 || !world.TryGet<Job>(person, out var job))
        {
            return null;
        }
        var workplace = new Entity(job.Workplace);
        return world.TryGet<Building>(workplace, out var building) && building.Kind.NeedsTool
            && world.TryGet<Stock>(workplace, out var stock) && stock.Held[Good.Tool] > 0
                ? GoTo(world, ways, person, workplace) ?? Act.Take(workplace, Good.Tool, 1)
                : null;
    }

    // A walk, or null when the person is already there. A walk with no way ends the errand.
    internal static Act? GoTo(World world, Ways ways, Entity person, Entity target)
    {
        var at = world.Get<Position>(person);
        if (Reach.At(world, at, target))
        {
            return null;
        }
        return world.Has<Position>(target) && ways.CanReach(world, Cell.Of(at), Reach.Goal(world, target))
            ? Act.WalkTo(target)
            : new Act(Deed.Walk);
    }

    private static Deed DeedOf(World world, Errand errand) => errand.Kind switch
    {
        ErrandKind.Build => Deed.Build,
        ErrandKind.Chop => Deed.Chop,
        ErrandKind.Sow => Deed.Sow,
        ErrandKind.Harvest => Deed.Harvest,
        _ => world.TryGet<Building>(new(errand.To), out var building) ? building.Kind.Recipe?.Deed ?? Deed.Wait : Deed.Wait,
    };
}
