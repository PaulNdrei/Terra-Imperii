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

/// <summary>What the places of the goods must know about a building, in the space of its site.</summary>
/// <param name="Type">The type of the building.</param>
/// <param name="Fit">From the model to the site.</param>
/// <param name="Ground">The ground that the model covers.</param>
/// <param name="Store">The place for goods that the model has.</param>
internal readonly record struct Rooms(BuildingType Type, Transform3D Fit, Rect2 Ground, Vector3 Store);

/// <summary>
/// Where each building keeps its goods, so that the player sees how full it is. Each good has its own free place, with
/// room for all that the building takes. A test proves both with the real models.
/// </summary>
internal static class StockPlaces
{
    private const float Quarter = Mathf.Pi / 2;

    // Five kinds of goods, up to 80 of each one, must fit in a store. So a sack stands for three, and a block for two.
    private static readonly Form StoreWood = new(3, 1, 8, true, 1.2f);
    private static readonly Form StoreStone = new(3, 1, 4, Units: 2);
    private static readonly Form StoreSacks = new(6, 3, 2, Units: 3);
    private static readonly Form StoreBread = new(4, 2, 2);
    private static readonly Form StoreTools = new(1, 5, 16);
    private static readonly Form HomeWood = new(2, 1, 4, true);
    private static readonly Form HomeBread = new(1, 1, 2, Units: 12);
    private static readonly Form HomeSacks = new(1, 1, 1, Units: 7);
    private static readonly Form SiteStone = new(4, 2, 4);
    private static readonly Form FarmSacks = new(5, 2, 2, Units: 3);
    private static readonly Form QuarryStone = new(3, 2, 2);
    private static readonly Form MillFlour = new(3, 3, 2);
    private static readonly Form FourPieces = new(2, 2, 1);
    private static readonly Form BakeryBread = new(3, 1, 2);
    private static readonly Form WellJars = new(8, 1, 1, Bend: 1.38f);
    private static readonly Form FewTools = new(1, 1, 3);

    /// <summary>The forms that this file uses for a good. A test proves that each one can stand.</summary>
    public static IEnumerable<Form> Forms(Good good) => good switch
    {
        Good.Wood => [HomeWood, StoreWood],
        Good.Stone => [StoreStone, SiteStone, QuarryStone],
        Good.Grain or Good.Flour => [HomeSacks, StoreSacks, FarmSacks, MillFlour, FourPieces],
        Good.Bread => [HomeBread, StoreBread, BakeryBread],
        Good.Water => [FourPieces, WellJars],
        Good.Tool => [StoreTools, FewTools],
        _ => [],
    };

    public static Shelf Of(Rooms rooms, Good good, bool isSite)
    {
        if (isSite)
        {
            return Site(rooms, good);
        }
        if (rooms.Type == BuildingType.Store)
        {
            return Store(good, rooms.Store.Y);
        }
        if (good == Good.Wood && HomeKinds.Of(rooms.Type) is not null)
        {
            // In the strip beside the wall: inside, the logs would lie on the beds.
            return new(rooms.Type == BuildingType.BrickHouse ? At(4.6f, 0, -0.7f, Quarter) : At(-2.66f, 0, 0, Quarter), HomeWood, 1, true);
        }
        return Inside(rooms, good);
    }

    // Wood and stone are too heavy for the floor. They stand in the strips beside the walls, inside the own site. The
    // rest stays dry inside, in the bays at the two sides of the way through the middle.
    private static Shelf Store(Good good, float floor) => good switch
    {
        Good.Wood => new(At(4.5f, 0, 2.2f, Quarter), StoreWood, 4, true),
        Good.Stone => new(At(-4.75f, 0, 3, Quarter), StoreStone, 4, true),
        Good.Grain => new(At(-2.9f, floor, -3.12f, Quarter), StoreSacks, 1, false),
        Good.Flour => new(At(-2.9f, floor, 0.3f, Quarter), StoreSacks, 1, false),
        Good.Bread => new(At(2.25f, floor, -0.95f, Quarter), StoreBread, 1, false),
        _ => new(At(2.35f, floor, 1.7f, 0), StoreTools, 1, false),
    };

    // At the front, where the carriers come from and where no rope is. The stones lie beside the wood.
    private static Shelf Site(Rooms rooms, Good good)
    {
        // The scaffold of the bakery stands at the right, and the well fills its whole site.
        var (left, front) = rooms.Type switch
        {
            BuildingType.Bakery => (1.75f, 0.75f),
            BuildingType.Well => (-1.6f, 1.05f),
            _ => (0f, 0.3f),
        };
        var ground = rooms.Ground;
        var x = good == Good.Stone ? Mathf.Max(ground.End.X - 4.05f, ground.Position.X + 1.2f) : ground.End.X - 1.4f;
        return new(At(x - left, 0, ground.End.Y + front, 0), good == Good.Stone ? SiteStone : Stacks.Loose(good), 1, true);
    }

    // These places are in the space of the model, so they stay between its things when the model has another size.
    private static Shelf Inside(Rooms rooms, Good good)
    {
        var (x, y, z, turn, form) = (rooms.Type, good) switch
        {
            (BuildingType.Hut, Good.Bread) => (-1.55f, 0.05f, 1.15f, 0f, HomeBread),
            (BuildingType.Hut, Good.Grain) => (-1.02f, 0.05f, -1.4f, 0, HomeSacks),
            (BuildingType.BrickHouse, Good.Bread) => (-0.17f, 0.12f, -1.1f, 0, HomeBread),
            (BuildingType.BrickHouse, Good.Grain) => (-0.17f, 0.12f, 0.1f, 0, HomeSacks),
            (BuildingType.Bakery, Good.Flour) => (3.5f, 0.12f, -2.5f, 0, FourPieces),
            (BuildingType.Bakery, Good.Water) => (2.4f, 0.12f, -2.5f, 0, FourPieces),
            (BuildingType.Bakery, Good.Bread) => (3.85f, 0.12f, 1.1f, Quarter, BakeryBread),
            (BuildingType.Mill, Good.Grain) => (4.07f, 0.12f, -2.7f, 0, FourPieces),
            (BuildingType.Mill, Good.Flour) => (3.85f, 0.12f, 1.12f, 0, MillFlour),
            (BuildingType.Farm, Good.Grain) => (2.95f, 0.06f, -0.3f, Quarter, FarmSacks),
            (BuildingType.Farm, Good.Tool) => (2.68f, 0.06f, 2.2f, Quarter, FewTools),
            (BuildingType.Quarry, Good.Stone) => (0.2f, 0.02f, 3.25f, 0, QuarryStone),
            (BuildingType.Quarry, Good.Tool) => (-2.4f, 0.02f, 3.3f, 0, FewTools),
            (BuildingType.WoodCamp, Good.Tool) => (-0.55f, 0.02f, -0.75f, 0, FewTools),
            (BuildingType.Well, Good.Water) => (0, 0.17f, 0, 0, WellJars),
            _ => (0, float.NaN, 0, 0, Stacks.Loose(good)),
        };
        return new(float.IsNaN(y) ? At(rooms.Store.X, rooms.Store.Y, rooms.Store.Z, 0) : new(new Basis(Vector3.Up, turn), rooms.Fit * new Vector3(x, y, z)), form, 1, false);
    }

    private static Transform3D At(float x, float y, float z, float turn) => new(new Basis(Vector3.Up, turn), new(x, y, z));
}
