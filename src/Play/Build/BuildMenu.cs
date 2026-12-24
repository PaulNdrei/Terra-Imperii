using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;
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

    /// <summary>These wait for their page, their controls or their models. With them, they get a key.</summary>
    public static IReadOnlyList<BuildingType> NotYet { get; } = [BuildingType.School, BuildingType.TrainingGround, BuildingType.Sheepfold, BuildingType.Weaver];

    /// <summary>The pages with the buildings of all peoples. A building has the same key everywhere.</summary>
    public static IReadOnlyList<MenuPage> Pages { get; } =
    [
        // First row: home and streets. Second row: material, grain and its water. Third row: bread.
        new("Village",
        [
            ('Q', BuildingType.Hut),
            ('W', BuildingType.Store),
            ('E', BuildingType.Well),
            ('R', BuildingType.Road),
            ('A', BuildingType.WoodCamp),
            ('S', BuildingType.Quarry),
            ('D', BuildingType.Farm),
            ('F', BuildingType.Canal),
            ('Z', BuildingType.Mill),
            ('X', BuildingType.Bakery),
        ]),
        new("City",
        [
            ('Q', BuildingType.BrickHouse),
            ('W', BuildingType.Temple),
            ('E', BuildingType.Market),
        ]),
    ];

    /// <summary>A page with only what the people of this city build. The other places stay empty.</summary>
    public static MenuPage PageOf(World world, int page) => Pages[page] with
    {
        Entries = [.. Pages[page].Entries.Where(entry => Culture.PeopleOf(world).Builds(entry.Type))],
    };

    /// <summary>This page, or the next one with a building for the people of this city. After the last page comes the first one.</summary>
    public static int Next(World world, int page) =>
        Enumerable.Range(page, Pages.Count).Select(number => number % Pages.Count).First(number => PageOf(world, number).Entries.Count > 0);

    /// <summary>The units that the city does not have now. The player can build anyway, and the site waits.</summary>
    public static Amounts Missing(World world, BuildingType type, int copies = 1)
    {
        var cost = Culture.PeopleOf(world).Of(type).Cost;
        var there = Goods.CityGoods.Free(world);
        return GoodKinds.All.Aggregate(
            Amounts.Empty,
            (all, good) => all.With(good, Math.Max(0, (cost[good] * copies) - there[good])));
    }
}
