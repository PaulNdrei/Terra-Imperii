using Godot;
using Terra.Game.People;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Transport;

namespace Terra.Game.Play;

// What people carry: in the arms, on the shoulder or with a cart.
internal sealed partial class PeopleView
{
    // For each leader, the way of the cart: from the wheels to the poles.
    private readonly Dictionary<int, Vector2> _carts = [];

    private void FindCarts()
    {
        _carts.Clear();
        foreach (var (entity, carrier) in clock.Shown.All<Carrier>())
        {
            if (carrier.Leader != 0)
            {
                _carts[carrier.Leader] = Led is { Wheels: { } wheels } led && led.Person == carrier.Leader
                    ? led.Place - wheels
                    : Metres(carrier.Poles) - Metres(clock.Shown.Get<Position>(entity));
            }
        }
    }

    private static Load LoadOf(Good good) => good switch
    {
        Good.Wood => Load.Log,
        Good.Stone => Load.Block,
        Good.Grain or Good.Flour or Good.Wool => Load.Sack,
        Good.Clothes => Load.Basket,
        Good.Water => Load.Amphora,
        Good.Bread => Load.BreadBasket,
        _ => Load.None,
    };
}
