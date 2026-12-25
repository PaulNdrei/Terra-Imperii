using Godot;
using Terra.Play.Cities;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Transport;
using Position = Terra.Sim.Core.Position;

namespace Terra.Game.Play;

// The carts for the robot: `cart` is the place of the poles, `wheels` the one of the bed, `on-cart:Stone:4` asks for its load, and `pulls` for the player.
internal sealed partial class Robot
{
    private (Entity Entity, Carrier Component) FirstCart => play.World.Ours<Carrier>()[0];

    private Vector2 CartPlace(bool isWheels) =>
        (isWheels ? play.World.Get<Position>(FirstCart.Entity) : FirstCart.Component.Poles) is var at ? new(at.X / 1000f, at.Z / 1000f) : default;

    private bool? IsCart(string[] parts, int number) => parts[0] switch
    {
        "on-cart" => FirstCart.Component.Holds(Enum.Parse<Good>(parts[1])) is var held && (number == 0 ? held == 0 : held >= number),
        "pulls" => direct.Person != 0 && FirstCart.Component.Leader == direct.Person == (number != 0),
        "cart-led" => FirstCart.Component.Leader != 0 == (number != 0),
        _ => null,
    };
}
