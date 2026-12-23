using Godot;
using Terra.Game.Buildings;
using Terra.Sim.Buildings;
using Terra.Sim.Goods;
using Terra.Sim.Homes;

namespace Terra.Game.Goods;

/// <summary>A place for a good at a building, in the space of the site.</summary>
/// <param name="Place">The middle of the first block.</param>
/// <param name="Form">The form of one block.</param>
/// <param name="Blocks">The blocks that have room.</param>
/// <param name="OnGround">Outside, the stack stands on the land and not on the floor.</param>
internal readonly record struct Shelf(Transform3D Place, Form Form, int Blocks, bool OnGround)
{
    /// <summary>More units have no room, so the picture leaves them out.</summary>
    public int Most(Good good) => Stacks.Most(good, Form) * Blocks;
}

/// <summary>Where each building keeps its goods, so that the player sees how full it is.</summary>
internal static class StockPlaces
{
    private const float Quarter = Mathf.Pi / 2;

    private static readonly Form HomeWood = new(3, 1, 4, true);
    private static readonly Form HomeBread = new(1, 2, 2);
    private static readonly Form HomeSacks = new(1, 2, 1);
    private static readonly Form StoreWood = new(3, 1, 7, true);
    private static readonly Form StoreStone = new(3, 1, 4);
    private static readonly Form StoreSacks = new(6, 3, 2);
    private static readonly Form StoreBread = new(4, 2, 2);
    private static readonly Form StoreTools = new(1, 5, 8);
    private static readonly Form SiteStone = new(4, 2, 4);
    private static readonly Form FarmSacks = new(4, 3, 2);
    private static readonly Form WorkSacks = new(3, 3, 2);

    /// <summary>The forms that this file uses for a good. A test proves that each one can stand.</summary>
    public static IEnumerable<Form> Forms(Good good) => good switch
    {
        Good.Wood => [HomeWood, StoreWood],
        Good.Stone => [StoreStone, SiteStone],
        Good.Grain or Good.Flour => [HomeSacks, StoreSacks, FarmSacks, WorkSacks],
        Good.Bread => [HomeBread, StoreBread],
        Good.Tool => [StoreTools],
        _ => [],
    };

    public static Shelf Of(BuildingView view, Good good, bool isSite)
    {
        var ground = view.Model.Ground;
        var type = view.Building.Type;
        var store = view.Model.Marker("Store").Origin;
        if (isSite)
        {
            // Beside the front, where the carriers come from. The stones lie beside the wood.
            var x = good == Good.Stone ? Mathf.Max(ground.End.X - 4.05f, ground.Position.X + 1.2f) : ground.End.X - 1.3f;
            return new(At(x, 0, ground.End.Y + 0.1f, 0), good == Good.Stone ? SiteStone : Stacks.Loose(good), 1, true);
        }
        if (type == BuildingType.Store)
        {
            return Store(good, store.Y);
        }
        if (HomeKinds.Of(type) is not null)
        {
            if (good == Good.Wood)
            {
                // In the strip beside the wall: inside, the logs would lie on the beds.
                return new(type == BuildingType.BrickHouse ? At(4.55f, 0, -0.7f, Quarter) : At(-2.58f, 0, 0, Quarter), HomeWood, 1, true);
            }

            // Between the fire and the shelf there is room for one row: the bread at the left and the grain at the right.
            var back = type == BuildingType.BrickHouse ? new Vector2(-0.2f, 0.3f) : Vector2.Zero;
            var isBread = good == Good.Bread;
            return new(At(store.X + back.X + (isBread ? -0.4f : 0.68f), store.Y, store.Z + back.Y, Quarter), isBread ? HomeBread : HomeSacks, 1, false);
        }
        var form = good is Good.Grain or Good.Flour ? (type == BuildingType.Farm ? FarmSacks : WorkSacks) : Stacks.Loose(good);
        return new(At(store.X, store.Y, store.Z, (int)good - 1), form, 1, false);
    }

    // Wood and stone are too heavy for the floor. They stand in the strips beside the walls, inside the own site. The
    // rest stays dry inside, in the bays at the two sides of the way through the middle.
    private static Shelf Store(Good good, float floor) => good switch
    {
        Good.Wood => new(At(4.56f, 0, 2.2f, Quarter), StoreWood, 4, true),
        Good.Stone => new(At(-4.72f, 0, 3, Quarter), StoreStone, 4, true),
        Good.Grain => new(At(-2.9f, floor, -3.3f, Quarter), StoreSacks, 1, false),
        Good.Flour => new(At(-2.9f, floor, 0.3f, Quarter), StoreSacks, 1, false),
        Good.Bread => new(At(2.25f, floor, -0.95f, Quarter), StoreBread, 1, false),
        _ => new(At(2.35f, floor, 1.7f, 0), StoreTools, 1, false),
    };

    private static Transform3D At(float x, float y, float z, float turn) => new(new Basis(Vector3.Up, turn), new(x, y, z));
}
