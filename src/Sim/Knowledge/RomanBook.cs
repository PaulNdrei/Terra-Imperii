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
        new(Piece.Sickle, Realm.Earth, 10) { Skill = Skill.Farming, Practice = 20_000, TradeDays = 5, Gain = Gain.Harvest, Percent = 20 },
        new(Piece.Plough, Realm.Earth, 16, Piece.SeedRows) { Skill = Skill.Farming, Practice = 60_000, TradeDays = 8, Gain = Gain.Sowing, Percent = 25 },
        new(Piece.ThreshingFloor, Realm.Earth, 14, Piece.Sickle) { Skill = Skill.Farming, Practice = 50_000, Gain = Gain.Barn, Percent = 50 },
        new(Piece.Calendar, Realm.Earth, 20, Piece.Writing) { Gain = Gain.Harvest, Percent = 20 },

        new(Piece.Wedges, Realm.Stone, 8) { Skill = Skill.Quarrying, Practice = 16_000, Gain = Gain.Digging, Percent = 20 },
        new(Piece.Mortar, Realm.Stone, 10) { Skill = Skill.Building, Practice = 8_000, TradeDays = 5, Gain = Gain.Building, Percent = 20 },
        new(Piece.Bricks, Realm.Stone, 12, Piece.Mortar) { Skill = Skill.Building, Practice = 10_000, TradeDays = 6, Opens = BuildingType.BrickHouse },
        new(Piece.Arch, Realm.Stone, 18, Piece.Mortar, Piece.Wedges) { Skill = Skill.Building, Practice = 30_000, TradeDays = 8, Opens = BuildingType.Temple },
        new(Piece.Crane, Realm.Stone, 24, Piece.Arch, Piece.WellPulley) { Gain = Gain.Building, Percent = 30 },

        new(Piece.AxeHeads, Realm.Hands, 8) { Skill = Skill.Woodcutting, Practice = 14_000, Gain = Gain.Chopping, Percent = 20 },
        new(Piece.FrameSaw, Realm.Hands, 12, Piece.AxeHeads) { Skill = Skill.Woodcutting, Practice = 36_000, Gain = Gain.Building, Percent = 10 },
        new(Piece.DomeOven, Realm.Hands, 10) { Skill = Skill.Baking, Practice = 10_000, Gain = Gain.Bread, Percent = 20 },
        new(Piece.Millstones, Realm.Hands, 10) { Skill = Skill.Milling, Practice = 10_000, TradeDays = 5, Gain = Gain.Grinding, Percent = 25 },
        new(Piece.WaterWheel, Realm.Hands, 24, Piece.Millstones, Piece.WellPulley) { Gain = Gain.Grinding, Percent = 40 },
        new(Piece.WellPulley, Realm.Hands, 10) { TradeDays = 6, Gain = Gain.Water, Percent = 30 },

        new(Piece.Writing, Realm.People, 10) { TradeDays = 6, Gain = Gain.Lessons, Percent = 25 },
        new(Piece.Weights, Realm.People, 10) { TradeDays = 3, Opens = BuildingType.Market },
        new(Piece.Accounts, Realm.People, 16, Piece.Writing, Piece.Weights) { Gain = Gain.Shelves, Percent = 25 },
        new(Piece.Herbs, Realm.People, 20, Piece.Writing) { TradeDays = 8, Gain = Gain.LongLife, Percent = 8 },
    ];
}
