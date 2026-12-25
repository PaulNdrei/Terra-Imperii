using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Transport;
using Terra.Sim.Work;

namespace Terra.Play.Words;

/// <summary>Says what is on a cart, who leads it and where it goes.</summary>
public static class CartWords
{
    public static string Name(World world, Texts texts, int cart) => texts[$"cart.{world.Get<Carrier>(new(cart)).Type}"];

    public static string Load(World world, Texts texts, int cart) =>
        world.Get<Carrier>(new(cart)) is { Load: not Good.None } carrier
            ? texts["cart.load", texts[$"units.{carrier.Load}", carrier.Amount]]
            : texts["cart.empty"];

    public static string Doing(World world, Texts texts, int cart)
    {
        var carrier = world.Get<Carrier>(new(cart));
        if (carrier.Leader != 0)
        {
            var name = PersonWords.Name(world, texts, carrier.Leader);

            // The player leads this person and needs no words for the aim.
            return world.Has<Errand>(new(carrier.Leader))
                ? texts["cart.led", name, PersonWords.Doing(world, texts, carrier.Leader)]
                : texts["cart.hand", name];
        }
        return texts[carrier.Load != Good.None ? "cart.waits" : Rests.IsHome(world, new(cart), carrier) ? "cart.home" : "cart.away"];
    }
}
