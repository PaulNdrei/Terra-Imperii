using Terra.Sim.Goods;

namespace Terra.Sim.Living;

/// <summary>What keeps a person alive. Each value goes from 0 (very bad) to 1000 (very good).</summary>
/// <param name="Food">At 0, the person starves and loses health.</param>
/// <param name="Water">At 0, the person loses health.</param>
/// <param name="Sleep">A tired person is unhappy, but does not die of it.</param>
/// <param name="Warmth">It falls only in winter. At 0, the person loses health.</param>
/// <param name="Health">At 0, the person dies. It comes back when no other value is 0.</param>
/// <param name="LastMeal">Bread, or grain in worse times.</param>
public sealed record Needs(int Food, int Water, int Sleep, int Warmth, int Health, Good LastMeal)
{
    public const int Full = 1_000;

    /// <summary>A person with less looks for a remedy when the work of this moment ends.</summary>
    public const int Low = 400;

    /// <summary>A person with less wakes up for it.</summary>
    public const int Urgent = 150;

    /// <summary>What an adult uses up in one day.</summary>
    public const int FoodPerDay = 600;

    public static Needs Fresh { get; } = new(800, 800, 900, Full, Full, Good.Bread);

    /// <summary>What one unit gives. A sack of grain gives more as bread than as porridge.</summary>
    public static int FoodIn(Good good) => good switch
    {
        Good.Bread => 150,
        Good.Grain => 500,
        _ => 0,
    };

    /// <summary>The units that this person can eat now.</summary>
    public int Appetite(Good good) => FoodIn(good) == 0 ? 0 : (Full - Food) / FoodIn(good);
}

public enum DeathCause : byte
{
    OldAge,
    Hunger,
    Thirst,
    Cold,
    Combat,
}
