using Terra.Sim.Core;
using Terra.Sim.Terrain;

namespace Terra.Sim.Goods;

/// <summary>Goods on the ground. The entity also has a <see cref="Position"/>.</summary>
/// <param name="Good">The only good in the pile.</param>
/// <param name="Amount">The number of units. An empty pile does not exist.</param>
/// <param name="Since">The tick when the first unit came. Carriers prefer an old pile.</param>
public sealed record Pile(Good Good, int Amount, long Since);

public static class Piles
{
    /// <summary>Puts goods on the ground. They join a pile of the same good in the same cell.</summary>
    public static Entity Drop(World world, Position at, Good good, int amount)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(amount);
        foreach (var (entity, pile) in world.All<Pile>())
        {
            if (pile.Good == good && Cell.Of(world.Get<Position>(entity)) == Cell.Of(at))
            {
                world.Set(entity, pile with { Amount = pile.Amount + amount });
                return entity;
            }
        }
        var created = world.Create();
        world.Set(created, at);
        world.Set(created, new Pile(good, amount, world.Now));
        return created;
    }

    public static void Take(World world, Entity entity, int amount)
    {
        var pile = world.Get<Pile>(entity);
        if (pile.Amount == amount)
        {
            world.Destroy(entity);
            return;
        }
        ArgumentOutOfRangeException.ThrowIfGreaterThan(amount, pile.Amount);
        world.Set(entity, pile with { Amount = pile.Amount - amount });
    }
}
