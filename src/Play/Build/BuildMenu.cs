using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Goods;

namespace Terra.Play.Build;

/// <summary>The buildings of the menu, each with its key. The keys are a grid, as the left hand lies on them.</summary>
public static class BuildMenu
{
    public const string Keys = "QWERASDFZXCV";
    public const int Columns = 4;

    /// <summary>First row: home and streets. Second row: material, grain and the better home. Third row: bread and a good life.</summary>
    public static IReadOnlyList<(char Key, BuildingType Type)> Entries { get; } =
    [
        ('Q', BuildingType.Hut),
        ('W', BuildingType.Store),
        ('E', BuildingType.Well),
        ('R', BuildingType.Road),
        ('A', BuildingType.WoodCamp),
        ('S', BuildingType.Quarry),
        ('D', BuildingType.Farm),
        ('F', BuildingType.BrickHouse),
        ('Z', BuildingType.Mill),
        ('X', BuildingType.Bakery),
        ('C', BuildingType.Temple),
        ('V', BuildingType.Market),
    ];

    public static BuildingType? Of(char key) =>
        Entries.Where(entry => entry.Key == key).Select(entry => (BuildingType?)entry.Type).FirstOrDefault();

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
