using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Goods;

namespace Terra.Play.Build;

/// <summary>One page of the menu. Its keys are a grid, as the left hand lies on them.</summary>
/// <param name="Name">The key of the text is <c>menu.</c> and this name.</param>
public sealed record MenuPage(string Name, IReadOnlyList<(char Key, BuildingType Type)> Entries)
{
    public BuildingType? Of(char key) =>
        Entries.Where(entry => entry.Key == key).Select(entry => (BuildingType?)entry.Type).FirstOrDefault();
}

/// <summary>
/// The buildings of the menu, each with its key. The menu always opens on the first page, so a building of a village
/// is two keys and a building of a city is three, and the fingers can learn them.
/// </summary>
public static class BuildMenu
{
    public const string Keys = "QWERASDFZXCV";
    public const int Columns = 4;

    /// <summary>These wait for their page or their controls. With them, they get a key.</summary>
    public static IReadOnlyList<BuildingType> NotYet { get; } = [BuildingType.School, BuildingType.TrainingGround];

    public static IReadOnlyList<MenuPage> Pages { get; } =
    [
        // First row: home and streets. Second row: material, grain and sheep. Third row: bread and clothes.
        new("Village",
        [
            ('Q', BuildingType.Hut),
            ('W', BuildingType.Store),
            ('E', BuildingType.Well),
            ('R', BuildingType.Road),
            ('A', BuildingType.WoodCamp),
            ('S', BuildingType.Quarry),
            ('D', BuildingType.Farm),
            ('F', BuildingType.Sheepfold),
            ('Z', BuildingType.Mill),
            ('X', BuildingType.Bakery),
            ('C', BuildingType.Weaver),
        ]),
        new("City",
        [
            ('Q', BuildingType.BrickHouse),
            ('W', BuildingType.Temple),
            ('E', BuildingType.Market),
        ]),
    ];

    /// <summary>The units that the city does not have now. The player can build anyway, and the site waits.</summary>
    public static Amounts Missing(World world, BuildingType type, int copies = 1)
    {
        var cost = BuildingKinds.Of(type).Cost;
        var there = Goods.CityGoods.Free(world);
        return GoodKinds.All.Aggregate(
            Amounts.Empty,
            (all, good) => all.With(good, Math.Max(0, (cost[good] * copies) - there[good])));
    }
}
