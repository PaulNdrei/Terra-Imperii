using Godot;
using Terra.Sim.Core;
using Terra.Sim.Transport;

namespace Terra.Game.Play;

// Who pulls a cart, and where it stands behind them.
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
}
