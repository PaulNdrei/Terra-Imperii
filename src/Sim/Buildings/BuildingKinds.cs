using Terra.Sim.Actions;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Goods;
using Terra.Sim.Herding;

namespace Terra.Sim.Buildings;

public enum BuildingType : byte
{
    Hut,
    Store,
    WoodCamp,
    Quarry,
    Farm,
    Mill,
    Bakery,
    Well,
    Road,
    BrickHouse,
    Temple,
    Market,
    School,
    TrainingGround,
    Sheepfold,
    Weaver,
    Canal,
    Footbridge,
}

/// <summary>What the workers of a building make in it.</summary>
/// <param name="Deed">The work that a person does with the body.</param>
/// <param name="In">The goods for one batch. They go away when the batch is ready.</param>
/// <param name="Out">The goods of one batch.</param>
/// <param name="Amount">The number of units in one batch.</param>
/// <param name="Work">The work for one batch. An average adult does 100 in a tick.</param>
public sealed record Recipe(Deed Deed, Amounts In, Good Out, int Amount, int Work);

/// <summary>
/// A floor over the ground, such as the one of a bridge. The player drags it to its length, and its row gives the cost and
/// the work of one cell of the length. People come on it only at its two ends.
/// </summary>
/// <param name="Most">The most cells of water that it crosses.</param>
/// <param name="Ramp">The dry cells at each end, where the floor rises from the ground.</param>
/// <param name="Rise">How much its middle is over its ends, in thousandths of its length.</param>
/// <param name="BankRise">The largest difference of height between its ends, in millimetres.</param>
/// <param name="TakesWheels">Carts can use it too.</param>
public sealed record Deck(int Most, int Ramp, int Rise, int BankRise, bool TakesWheels);

/// <summary>One row of the table of buildings.</summary>
/// <param name="Width">The cells along the front.</param>
/// <param name="Depth">The cells from the front to the back.</param>
/// <param name="Cost">The goods that carriers bring to the site.</param>
/// <param name="Work">The work to build it.</param>
/// <param name="MostRise">The largest difference of height under it, in millimetres.</param>
public sealed record BuildingKind(int Width, int Depth, Amounts Cost, int Work, int MostRise)
{
    public int Jobs { get; init; }

    public Skill Skill { get; init; }

    /// <summary>The workers take a tool here. Without one, they work slowly.</summary>
    public bool NeedsTool { get; init; }

    public Recipe? Recipe { get; init; }

    /// <summary>The good that the workers bring here from outside, such as the grain of the fields.</summary>
    public Good Gathers { get; init; }

    /// <summary>The most units of each finished good. The work stops at this number.</summary>
    public int OutputLimit { get; init; }

    /// <summary>For a store: the most units of each good.</summary>
    public int ShelfLimit { get; init; }

    /// <summary>What it takes out of the ground, or nothing. It stands only in a zone that has it.</summary>
    public Good Digs => Recipe is { Deed: Deed.Dig } recipe ? recipe.Out : Good.None;

    /// <summary>People walk over it.</summary>
    public bool Open { get; init; }

    /// <summary>The floor that people walk on, when it is over the ground.</summary>
    public Deck? Deck { get; init; }

    /// <summary>The work to take it down, in thousandths of the work to build it.</summary>
    public int Down { get; init; } = 500;

    /// <summary>The same row for a building of this length.</summary>
    internal BuildingKind Along(int length) => this with { Depth = length, Cost = Cost.Times(length), Work = Work * length };
}

public static class BuildingKinds
{
    private static readonly BuildingKind[] Kinds =
    [
        // Hut
        new(3, 3, Amounts.Of((Good.Wood, 8)), 60_000, 1_500),
        // Store
        new(5, 6, Amounts.Of((Good.Wood, 12), (Good.Stone, 4)), 100_000, 2_500) { ShelfLimit = 80 },
        // WoodCamp
        new(5, 4, Amounts.Of((Good.Wood, 4)), 30_000, 3_000)
        {
            Jobs = 3,
            Skill = Skill.Woodcutting,
            NeedsTool = true,
        },
        // Quarry
        new(6, 5, Amounts.Of((Good.Wood, 6)), 50_000, 6_000)
        {
            Jobs = 3,
            Skill = Skill.Quarrying,
            NeedsTool = true,
            Recipe = new(Deed.Dig, Amounts.Empty, Good.Stone, 1, 40_000),
            OutputLimit = 12,
        },
        // Farm
        new(6, 5, Amounts.Of((Good.Wood, 5)), 30_000, 2_500)
        {
            Jobs = 3,
            Skill = Skill.Farming,
            NeedsTool = true,
            Gathers = Good.Grain, // A people can have its own crop: see PeopleKind.Grow.
            OutputLimit = 40,
        },
        // Mill
        new(6, 5, Amounts.Of((Good.Wood, 8), (Good.Stone, 8)), 90_000, 2_500)
        {
            Jobs = 1,
            Skill = Skill.Milling,
            Recipe = new(Deed.Grind, Amounts.Of((Good.Grain, 1)), Good.Flour, 1, 20_000),
            OutputLimit = 12,
        },
        // Bakery
        new(6, 4, Amounts.Of((Good.Wood, 6), (Good.Stone, 8)), 80_000, 2_500)
        {
            Jobs = 1,
            Skill = Skill.Baking,
            Recipe = new(Deed.Bake, Amounts.Of((Good.Flour, 1), (Good.Water, 1)), Good.Bread, 6, 30_000),
            OutputLimit = 36,
        },
        // Well
        new(2, 2, Amounts.Of((Good.Stone, 6)), 40_000, 1_000)
        {
            Jobs = 1,
            Recipe = new(Deed.DrawWater, Amounts.Empty, Good.Water, 1, 8_000),
            OutputLimit = 8,
        },
        // Road: one cell
        new(1, 1, Amounts.Of((Good.Stone, 1)), 3_000, 2_000) { Open = true },
        // BrickHouse
        new(5, 4, Amounts.Of((Good.Wood, 8), (Good.Stone, 12)), 120_000, 2_000),
        // Temple
        new(5, 6, Amounts.Of((Good.Wood, 8), (Good.Stone, 30)), 240_000, 2_500),
        // Market
        new(5, 4, Amounts.Of((Good.Wood, 14), (Good.Stone, 6)), 80_000, 2_500),
        // School: one lesson makes no good. It teaches the city.
        new(4, 4, Amounts.Of((Good.Wood, 12), (Good.Stone, 6)), 100_000, 2_000)
        {
            Jobs = 1,
            Recipe = new(Deed.Teach, Amounts.Of((Good.Bread, 3), (Good.Wood, 1)), Good.None, 0, 240_000),
        },
        // TrainingGround: a yard with a fence, posts and wooden swords
        new(7, 6, Amounts.Of((Good.Wood, 14), (Good.Stone, 4)), 70_000, 1_500)
        {
            Jobs = 4,
            Skill = Skill.Fighting,
        },
        // Sheepfold: one batch is the wool of one sheep, and only in spring.
        new(7, 6, Amounts.Of((Good.Wood, 10)), 50_000, 2_500)
        {
            Jobs = 1,
            Skill = Skill.Herding,
            Recipe = new(Deed.Shear, Amounts.Empty, Good.Wool, Flocks.WoolOfASheep, 12_000),
            OutputLimit = 40,
        },
        // Weaver
        new(5, 4, Amounts.Of((Good.Wood, 10), (Good.Stone, 4)), 80_000, 2_500)
        {
            Jobs = 1,
            Skill = Skill.Weaving,
            Recipe = new(Deed.Weave, Amounts.Of((Good.Wool, 1)), Good.Clothes, 1, 20_000),
            OutputLimit = 12,
        },
        // Canal: one cell. It takes no goods, only the work to dig it.
        new(1, 1, Amounts.Empty, 6_000, 1_000) { Open = true },
        // Footbridge: two logs carry the boards of 2 m. Four builders need less than a minute and a half for a river of
        // 12 m. This is the time in which `DeckCrew` can carry each log and board to its place at a brisk walk.
        new(1, 1, Amounts.Of((Good.Wood, 2)), 50_000, 0)
        {
            Open = true,
            Deck = new(10, 1, 45, 700, false),

            // People carry each log back over the floor that gets shorter, so fewer of them can work at the same time.
            Down = 1_200,
        },
    ];

    /// <summary>The numbers of a building as these people make it.</summary>
    public static BuildingKind Of(BuildingType type, Civilization builders, int length = 0) => PeopleKinds.Of(builders).Of(type, length);

    /// <summary>It lies open on the ground, such as a road. This is the same for each people.</summary>
    public static bool IsOpen(BuildingType type) => Shared(type).Open;

    /// <summary>
    /// The row that a people can take or change. Only their tables read it: a price or a job always belongs to a people.
    /// </summary>
    internal static BuildingKind Shared(BuildingType type) => Kinds[(int)type];
}
