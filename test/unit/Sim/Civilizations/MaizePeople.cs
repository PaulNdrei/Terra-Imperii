using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Goods;

namespace Terra.Sim.Tests.Civilizations;

// A people that only the tests know. They grind and cook in one place, the market, and so they have no mill and no
// bakery. They also have no temple, no brick house and no school. The game never sees their number.
internal static class MaizePeople
{
    public static readonly Civilization Civilization = (Civilization)200;

    public static readonly BuildingType[] Lacks =
        [BuildingType.Mill, BuildingType.Bakery, BuildingType.BrickHouse, BuildingType.Temple, BuildingType.School];

    static MaizePeople() => PeopleKinds.Add(Civilization, Kind);

    public static PeopleKind Kind { get; } = new(
        new()
        {
            { BuildingType.Hut, shared => shared with { Cost = Amounts.Of((Good.Wood, 6)) } },
            BuildingType.Store,
            BuildingType.WoodCamp,
            BuildingType.Quarry,
            BuildingType.Farm,
            BuildingType.Well,
            BuildingType.Road,
            {
                BuildingType.Market, shared => shared with
                {
                    Jobs = 1,
                    Skill = Skill.Baking,
                    Recipe = new(Deed.Bake, Amounts.Of((Good.Grain, 1), (Good.Water, 1)), Good.Bread, 5, 40_000),
                    OutputLimit = 30,
                }
            },
        },
        ["Maize Hill", "Green Valley"]);

    /// <summary>The city of the player, or another one, becomes a city of this people.</summary>
    public static void Settle(SmallTown town) => Culture.Settle(town.World, Civilization);
}
