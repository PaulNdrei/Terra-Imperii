namespace Terra.Sim.Cities.Planning;

/// <summary>The wishes of a small town that wants to live well.</summary>
internal static class PlanTable
{
    public static Plans Usual { get; } = new()
    {
        Wishes =
        [
            new(Want.Wood, 40) { First = 100, Fear = Fear.Cold, FearPoints = 60, PeopleForOne = 45, MoreFrom = 50 },
            new(Want.Water, 45) { First = 60, Fear = Fear.FarWater, FearPoints = 20, PeopleForOne = 30 },
            new(Want.Field, 60) { First = 40, Fear = Fear.Hunger, FearPoints = 60, PeopleForOne = 16 },
            new(Want.Craft, 65) { Fear = Fear.Hunger, FearPoints = 20, PeopleForOne = 90 },
            new(Want.Meals, 64) { Fear = Fear.Hunger, FearPoints = 20, PeopleForOne = 45 },
            new(Want.Stone, 50) { Fear = Fear.NoStone, FearPoints = 40 },
            new(Want.Beds, 35) { Fear = Fear.FullHomes, FearPoints = 40 },
            new(Want.Shelves, 45) { PeopleForOne = 45 },
            new(Want.Market, 50) { From = 35 },
            new(Want.Temple, 48) { From = 35 },
            new(Want.School, 40) { From = 25 },
        ],
    };
}
