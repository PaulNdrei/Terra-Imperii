using Godot;
using Terra.Game.Goods;
using Terra.Sim.Goods;
using Terra.Sim.Transport;

namespace Terra.Game.Transport;

/// <summary>How the goods lie on the bed of a cart. A good that has no room in two layers gets pieces with more units.</summary>
internal static class CartLoad
{
    /// <summary>The bed in metres: its length, and its width between the boards.</summary>
    public const float Long = 1.36f;
    public const float Wide = 1.0f;

    /// <summary>The top of the boards of the floor.</summary>
    public const float Floor = 0.62f;

    /// <summary>The middle of the bed is a little behind the wheels, so the poles are light in the hands.</summary>
    public const float Middle = -0.06f;

    // The goods of a pile are large, so that people see them from above. Eight such blocks would hide the cart.
    private const float Size = 0.8f;

    /// <summary>From the space of a stack to the one of the cart. The logs lie along the way.</summary>
    public static Transform3D Bed { get; } = new(new Basis(Vector3.Up, -Mathf.Pi / 2).Scaled(Vector3.One * Size), new(0, Floor, Middle));

    public static Form FormOf(Good good, CarrierType cart)
    {
        var size = Stacks.Size(good) * Size;
        var most = CarrierKinds.Of(cart).Capacity(good);
        if (good == Good.Wood)
        {
            return new(4, 1, 3);
        }
        var form = new Form(Math.Max(1, (int)(Long / size.X)), Math.Max(1, (int)(Wide / size.Z)), size.Y < 0.1f ? 6 : 2);
        var room = Stacks.Most(good, form);
        return room >= most ? form : form with { Units = Stacks.PieceUnits(good, form) * (int)Math.Ceiling((double)most / room) };
    }

    public static Transform3D[] Places(Good good, int amount, int seed, CarrierType cart) =>
        [.. Stacks.Of(good, amount, seed, FormOf(good, cart)).Select(unit => Bed * unit.Place)];
}
