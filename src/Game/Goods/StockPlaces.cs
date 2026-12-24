using Godot;
using Terra.Game.Buildings;
using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;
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
    public int Most(GoodLook look) => Stacks.Most(look, Form) * Blocks;
}

/// <summary>What the places of the goods must know about a building, in the space of its site.</summary>
/// <param name="Type">The type of the building.</param>
/// <param name="Model">The name of its model. Each model has its own free places.</param>
/// <param name="Fit">From the model to the site.</param>
/// <param name="Ground">The ground that the model covers.</param>
/// <param name="Store">The place for goods that the model has.</param>
internal readonly record struct Rooms(BuildingType Type, string Model, Transform3D Fit, Rect2 Ground, Vector3 Store);

/// <summary>
/// Where each building keeps its goods, so that the player sees how full it is. Each good has its own free place, with
/// room for all that the building takes. A test proves both with the real models.
/// </summary>
internal static class StockPlaces
{
    private const float Quarter = Mathf.Pi / 2;

    // Eight kinds of goods, up to 80 of each one, must fit in a store. So a sack stands for three, and a block for two.
    private static readonly Form StoreWood = new(3, 1, 8, true, 1.2f);
    private static readonly Form StoreStone = new(3, 1, 4, Units: 2);
    private static readonly Form StoreSacks = new(6, 3, 2, Units: 3);
    private static readonly Form StoreBread = new(4, 2, 2);
    private static readonly Form StoreBundles = new(2, 2, 2, Units: 10);
    private static readonly Form FoldBundles = new(3, 2, 2, Units: 4);
    private static readonly Form StoreTools = new(1, 5, 16);
    private static readonly Form CourtWood = new(7, 1, 7, true, Units: 2);
    private static readonly Form CourtStone = new(6, 1, 4, Units: 4);
    private static readonly Form CourtSacks = new(4, 3, 2, Units: 5);
    private static readonly Form CourtBread = new(5, 1, 3);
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
    private static readonly Form FewArms = new(1, 1, 4);

    // A shaft rolls away from the top of another one, so they lie side by side.
    private static readonly Form FewSpears = new(1, 4, 1);

    /// <summary>The goods that a market shows, when the city has them. Arms are not for sale.</summary>
    public static IReadOnlyList<Good> OnStalls { get; } = [Good.Bread, Good.Grain, Good.Flour, Good.Tool, Good.Water];

    // On the tables of the market.
    private static readonly Form StallBread = new(2, 1, 1);
    private static readonly Form StallSacks = new(1, 1, 2);
    private static readonly Form StallTools = new(1, 2, 3);
    private static readonly Form StallJars = new(2, 1, 1);

    /// <summary>The forms that this file uses for a good. A test proves that each one can stand.</summary>
    public static IEnumerable<Form> Forms(Good good) => good switch
    {
        Good.Wood => [HomeWood, StoreWood, CourtWood],
        Good.Stone => [StoreStone, CourtStone, SiteStone, QuarryStone],
        Good.Grain or Good.Flour => [StallSacks, HomeSacks, StoreSacks, CourtSacks, FarmSacks, MillFlour, FourPieces],
        Good.Bread => [StallBread, HomeBread, StoreBread, CourtBread, BakeryBread],
        Good.Water => [StallJars, FourPieces, WellJars],
        Good.Tool => [StallTools, StoreTools, FewTools],
        Good.Spear => [FewSpears],
        Good.Sword or Good.Sling or Good.Shield => [FewArms],
        Good.Wool => [StoreBundles, FoldBundles, FourPieces],
        Good.Clothes => [StoreBundles, FourPieces],
        _ => [],
    };

    /// <param name="builders">The people who built it. Their own look of a good can have another pile.</param>
    public static Shelf Of(Rooms rooms, Civilization builders, Good good, bool isSite)
    {
        if (isSite)
        {
            return Site(rooms, builders, good);
        }
        if (rooms.Type == BuildingType.Market)
        {
            return Stall(rooms, good);
        }
        if (rooms.Type == BuildingType.Store)
        {
            return rooms.Model == "egypt/granary" ? Granary(good, rooms.Store.Y) : Store(good, rooms.Store.Y);
        }
        if (good == Good.Wood && HomeKinds.Of(rooms.Type) is not null)
        {
            // In the strip beside the wall: inside, the logs would lie on the beds.
            var place = rooms.Model switch
            {
                "brick-house" => At(4.6f, 0, -0.7f, Quarter),

                // These have no strip at the side. Beside the door, and inside the wall of the garden.
                "egypt/house" => At(2.95f, 0, 2.88f, 0),
                "egypt/villa" => At(5.2f, 0, 8.12f, 0),
                _ => At(-2.66f, 0, 0, Quarter),
            };
            return new(place, HomeWood, 1, true);
        }
        return Inside(rooms, builders, good);
    }

    // The two empty tables of `market.py`: food on the one, tools and water on the other one. The numbers of a stall are
    // the same as there: its middle to the right and to the front, its turn, and the height of its table.
    private static Shelf Stall(Rooms rooms, Good good)
    {
        var isFood = good is Good.Bread or Good.Grain or Good.Flour;
        var (x, z, degrees, high) = (rooms.Model, isFood) switch
        {
            ("egypt/market", true) => (-2.7f, -2.3f, 5f, 0.455f),
            ("egypt/market", false) => (3.7f, 1.2f, -84f, 0.455f),
            (_, true) => (-2.6f, -2.1f, 6f, 0.885f),
            _ => (3.5f, 1.5f, -82f, 0.885f),
        };
        var (aside, form) = good switch
        {
            Good.Bread => (-0.7f, StallBread),
            Good.Grain => (0.33f, StallSacks),
            Good.Flour => (0.98f, StallSacks),
            Good.Tool => (-0.5f, StallTools),
            _ => (0.58f, StallJars),
        };
        var stall = new Transform3D(new Basis(Vector3.Up, Mathf.DegToRad(degrees)), new(x, high, z));
        return new(new(stall.Basis, rooms.Fit * (stall * new Vector3(aside, 0, 0.45f))), form, 1, false);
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
        Good.Wool => new(At(2.35f, floor, -2.85f, 0), StoreBundles, 1, false),
        Good.Clothes => new(At(1.2f, floor, 1.65f, 0), StoreBundles, 1, false),
        _ => new(At(2.35f, floor, 1.7f, 0), StoreTools, 1, false),
    };

    // It hardly rains in Egypt, so the goods stand in the court between the round towers. The way in from the gate stays
    // free, and the stones lie outside before the wall.
    private static Shelf Granary(Good good, float floor) => good switch
    {
        Good.Wood => new(At(1.68f, floor, 1.5f, Quarter), CourtWood, 1, false),
        Good.Stone => new(At(-4, 0, 5.4f, 0), CourtStone, 1, true),
        Good.Grain => new(At(4.38f, floor, -0.22f, 0), CourtSacks, 1, false),
        Good.Flour => new(At(-2.12f, floor, -0.17f, 0), CourtSacks, 1, false),
        Good.Bread => new(At(3.4f, floor, 3.6f, 0), CourtBread, 1, false),
        Good.Wool => new(At(1.9f, floor, -2.85f, 0), StoreBundles, 1, false),
        Good.Clothes => new(At(-1.9f, floor, -2.85f, 0), StoreBundles, 1, false),
        _ => new(At(-4, floor, 3.45f, Quarter), StoreTools, 1, false),
    };

    // At the front, where the carriers come from and where no rope is. The stones lie beside the wood.
    private static Shelf Site(Rooms rooms, Civilization builders, Good good)
    {
        // The scaffold of the bakery stands at the right, and the well fills its whole site.
        var (left, front) = rooms.Model switch
        {
            "bakery" => (1.75f, 0.75f),
            "well" => (-1.6f, 1.05f),
            "school" => (0, 1f),
            "egypt/well" => (0, 0.6f),
            _ => (0f, 0.3f),
        };
        var ground = rooms.Ground;
        var x = good == Good.Stone ? Mathf.Max(ground.End.X - 4.05f, ground.Position.X + 1.2f) : ground.End.X - 1.4f;
        return new(At(x - left, 0, ground.End.Y + front, 0), good == Good.Stone ? SiteStone : GoodLooks.Of(good, builders).Loose, 1, true);
    }

    // These places are in the space of the model, so they stay between its things when the model has another size.
    private static Shelf Inside(Rooms rooms, Civilization builders, Good good)
    {
        var (x, y, z, turn, form) = (rooms.Model, good) switch
        {
            ("hut", Good.Bread) => (-1.55f, 0.05f, 1.15f, 0f, HomeBread),
            ("hut", Good.Grain) => (-0.8f, 0.05f, -1.38f, 0, HomeSacks),
            ("brick-house", Good.Bread) => (-0.17f, 0.12f, -1.1f, 0, HomeBread),
            ("brick-house", Good.Grain) => (-0.17f, 0.12f, 0.1f, 0, HomeSacks),
            ("bakery", Good.Flour) => (3.5f, 0.12f, -2.5f, 0, FourPieces),
            ("bakery", Good.Water) => (2.4f, 0.12f, -2.5f, 0, FourPieces),
            ("bakery", Good.Bread) => (3.85f, 0.12f, 1.1f, Quarter, BakeryBread),
            ("mill", Good.Grain) => (4.07f, 0.12f, -2.7f, 0, FourPieces),
            ("mill", Good.Flour) => (3.85f, 0.12f, 1.12f, 0, MillFlour),
            ("farm-house", Good.Grain) => (2.95f, 0.06f, -0.3f, Quarter, FarmSacks),
            ("farm-house", Good.Tool) => (2.68f, 0.06f, 2.2f, Quarter, FewTools),
            ("sheepfold", Good.Wool) => (-5.15f, 0.13f, -2.46f, 0, FoldBundles),
            ("weaver", Good.Wool) => (0.82f, 0.13f, -2.2f, 0, FourPieces),
            ("weaver", Good.Clothes) => (-0.45f, 0.13f, -2.2f, 0, FourPieces),
            ("quarry", Good.Stone) => (0.2f, 0.02f, 3.25f, 0, QuarryStone),
            ("quarry", Good.Tool) => (-2.4f, 0.02f, 3.3f, 0, FewTools),
            ("wood-camp", Good.Tool) => (-0.55f, 0.02f, -0.75f, 0, FewTools),
            ("school", Good.Bread) => (-2.7f, 0.14f, 2.3f, 0, StoreBread),
            ("school", Good.Wood) => (1.4f, 0.14f, 2, 0, HomeWood),
            ("training-ground", Good.Spear) => (-3.1f, 0.05f, -3.25f, 0, FewSpears),
            ("training-ground", Good.Shield) => (-1.6f, 0.05f, -3, 0, FewArms),
            ("training-ground", Good.Sword) => (-0.8f, 0.05f, -2.95f, 0, FewArms),
            ("training-ground", Good.Sling) => (-0.15f, 0.05f, -3, 0, FewArms),
            ("well", Good.Water) => (0, 0.17f, 0, 0, WellJars),
            ("egypt/house", Good.Bread) => (0.12f, 0.08f, -0.23f, 0, HomeBread),
            ("egypt/house", Good.Grain) => (-0.16f, 0.08f, -1.82f, 0, HomeSacks),
            ("egypt/villa", Good.Bread) => (4.06f, 0.12f, -6.02f, 0, HomeBread),
            ("egypt/villa", Good.Grain) => (4.79f, 0.12f, -6.02f, 0, HomeSacks),
            ("egypt/bakery", Good.Flour) => (-3.91f, 0.1f, -2.36f, 0, FourPieces),
            ("egypt/bakery", Good.Water) => (-2.23f, 0.1f, -2.46f, 0, FourPieces),
            ("egypt/bakery", Good.Bread) => (-4.41f, 0.1f, 1.7f, 0, BakeryBread),
            _ => (0, float.NaN, 0, 0, GoodLooks.Of(good, builders).Loose),
        };
        return new(float.IsNaN(y) ? At(rooms.Store.X, rooms.Store.Y, rooms.Store.Z, 0) : new(new Basis(Vector3.Up, turn), rooms.Fit * new Vector3(x, y, z)), form, 1, false);
    }

    private static Transform3D At(float x, float y, float z, float turn) => new(new Basis(Vector3.Up, turn), new(x, y, z));
}
