using Terra.Sim.Buildings;
using Terra.Sim.Citizens;

namespace Terra.Sim.Knowledge;

/// <summary>
/// What a Roman city can learn. The first houses, the farm, the well, the mill and the bakery need nothing. The numbers
/// give something new about every 10 to 15 minutes to a player who builds a school in the first hour.
/// </summary>
internal static class RomanBook
{
    public static readonly PieceKind[] Kinds =
    [
        new(Piece.SeedRows, Realm.Earth, 8) { Skill = Skill.Farming, Practice = 14_000, Gain = Gain.Sowing, Percent = 25 },
        new(Piece.Sickle, Realm.Earth, 12) { Skill = Skill.Farming, Practice = 30_000, TradeDays = 5, Gain = Gain.Harvest, Percent = 20 },
        new(Piece.Plough, Realm.Earth, 24, Piece.SeedRows) { Skill = Skill.Farming, Practice = 80_000, TradeDays = 8, Gain = Gain.Sowing, Percent = 25 },
        new(Piece.ThreshingFloor, Realm.Earth, 20, Piece.Sickle) { Skill = Skill.Farming, Practice = 70_000, Gain = Gain.Barn, Percent = 50 },
        new(Piece.Calendar, Realm.Earth, 32, Piece.Writing) { Gain = Gain.Harvest, Percent = 20 },

        new(Piece.Wedges, Realm.Stone, 10) { Skill = Skill.Quarrying, Practice = 20_000, Gain = Gain.Digging, Percent = 20 },
        new(Piece.Mortar, Realm.Stone, 14) { Skill = Skill.Building, Practice = 12_000, TradeDays = 5, Gain = Gain.Building, Percent = 20 },
        new(Piece.Bricks, Realm.Stone, 16, Piece.Mortar) { Skill = Skill.Building, Practice = 24_000, TradeDays = 6, Opens = BuildingType.BrickHouse },
        new(Piece.Arch, Realm.Stone, 28, Piece.Mortar, Piece.Wedges) { Skill = Skill.Building, Practice = 40_000, TradeDays = 8, Opens = BuildingType.Temple },
        new(Piece.Crane, Realm.Stone, 36, Piece.Arch, Piece.WellPulley) { Gain = Gain.Building, Percent = 30 },

        new(Piece.AxeHeads, Realm.Hands, 8) { Skill = Skill.Woodcutting, Practice = 16_000, Gain = Gain.Chopping, Percent = 20 },
        new(Piece.FrameSaw, Realm.Hands, 18, Piece.AxeHeads) { Skill = Skill.Woodcutting, Practice = 50_000, Gain = Gain.Building, Percent = 10 },
        new(Piece.DomeOven, Realm.Hands, 14) { Skill = Skill.Baking, Practice = 10_000, Gain = Gain.Bread, Percent = 20 },
        new(Piece.Millstones, Realm.Hands, 12) { Skill = Skill.Milling, Practice = 10_000, TradeDays = 5, Gain = Gain.Grinding, Percent = 25 },
        new(Piece.WaterWheel, Realm.Hands, 36, Piece.Millstones, Piece.WellPulley) { Gain = Gain.Grinding, Percent = 40 },
        new(Piece.WellPulley, Realm.Hands, 14) { TradeDays = 6, Gain = Gain.Water, Percent = 30 },

        new(Piece.Writing, Realm.People, 12) { TradeDays = 6, Gain = Gain.Lessons, Percent = 25 },
        new(Piece.Weights, Realm.People, 14) { TradeDays = 3, Opens = BuildingType.Market },
        new(Piece.Accounts, Realm.People, 24, Piece.Writing, Piece.Weights) { Gain = Gain.Shelves, Percent = 25 },
        new(Piece.Herbs, Realm.People, 28, Piece.Writing) { TradeDays = 8, Gain = Gain.LongLife, Percent = 8 },
    ];
}
