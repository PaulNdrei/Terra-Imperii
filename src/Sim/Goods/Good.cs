using System.Collections.Immutable;
using Terra.Sim.Civilizations;
using Terra.Sim.Moods;

namespace Terra.Sim.Goods;

public enum Good : byte
{
    None,
    Wood,
    Stone,
    Grain,
    Flour,
    Bread,
    Water,

    /// <summary>The screen draws it as the tool of the work: an axe, a pick or a sickle.</summary>
    Tool,
}

/// <summary>How the homes keep a good.</summary>
public enum HomeUse : byte
{
    None,

    /// <summary>Food that is ready to eat. A home has it for one day.</summary>
    EachDay,

    /// <summary>Food that a home takes only while the city has nothing better.</summary>
    WorseTimes,

    /// <summary>It burns in the fire, so a home fills up in autumn.</summary>
    Winter,
}

/// <summary>What it is to eat a good.</summary>
/// <param name="Feeds">The food in one unit. An adult uses up <see cref="Living.Needs.FoodPerDay"/> in a day.</param>
/// <param name="Cause">The word for it in the reasons of the mood.</param>
/// <param name="Mood">What it adds to the mood. People eat the food with the best mood first.</param>
public sealed record Meal(int Feeds, MoodCause Cause, int Mood);

/// <summary>A good that grows in the fields.</summary>
/// <param name="Peoples">The peoples whose farms grow it. With no name, it is for all who have no crop of their own.</param>
public sealed record Crop(params ImmutableArray<Civilization> Peoples);

/// <summary>What a good is like. All rules read it from here, so a new good is one new row.</summary>
/// <param name="Weight">The weight of one unit, in kilograms.</param>
/// <param name="Hands">The hands that a load of it needs.</param>
/// <param name="MostInLoad">The most units in one load, for a very strong person.</param>
/// <param name="Stored">A store keeps it. Water stays at the well.</param>
public sealed record GoodKind(int Weight, int Hands, int MostInLoad, bool Stored)
{
    /// <summary>What one unit is worth. A full load of each good is worth about the same, so both hands are full on both ways.</summary>
    public int Price { get; init; } = 1;

    /// <summary>Neighbors offer it, ask for it and give it as a present.</summary>
    public bool IsTraded { get; init; }

    /// <summary>Null for a good that nobody eats.</summary>
    public Meal? Meal { get; init; }

    public HomeUse Home { get; init; }

    /// <summary>Null for a good that does not grow in a field.</summary>
    public Crop? Crop { get; init; }
}

public static class GoodKinds
{
    private static readonly GoodKind[] Kinds =
    [
        new(0, 0, 0, false),

        // Wood: a log
        new(20, 2, 2, true) { Price = 6, IsTraded = true, Home = HomeUse.Winter },

        // Stone: a block
        new(20, 2, 2, true) { Price = 7, IsTraded = true },

        // Grain: a sack. It gives more as bread than as porridge.
        new(15, 1, 3, true) { Price = 4, IsTraded = true, Meal = new(500, MoodCause.Porridge, -5), Home = HomeUse.WorseTimes, Crop = new() },

        // Flour: a sack
        new(15, 1, 3, true) { Price = 4 },

        // Bread: a loaf, in a basket
        new(1, 1, 12, true) { IsTraded = true, Meal = new(150, MoodCause.Bread, 10), Home = HomeUse.EachDay },

        // Water: a jar
        new(12, 1, 2, false),

        // Tool
        new(4, 1, 1, true) { Price = 15 },
    ];

    /// <summary>The number of rows, with <see cref="Good.None"/>.</summary>
    public static int Count => Kinds.Length;

    /// <summary>Each good, without <see cref="Good.None"/>. A loop over it makes no object.</summary>
    public static ImmutableArray<Good> All { get; } = [.. Enumerable.Range(1, Kinds.Length - 1).Select(good => (Good)good)];

    /// <summary>All that people eat, the best one first.</summary>
    public static ImmutableArray<Good> Foods { get; } = [.. All.Where(good => Of(good).Meal != null).OrderByDescending(good => Of(good).Meal!.Mood)];

    public static ImmutableArray<Good> Traded { get; } = [.. All.Where(good => Of(good).IsTraded)];

    public static GoodKind Of(Good good) => Kinds[(int)good];

    /// <summary>What the farms of a people grow.</summary>
    public static Good CropOf(Civilization people)
    {
        var shared = Good.None;
        foreach (var good in All)
        {
            if (Of(good).Crop is not { } crop)
            {
                continue;
            }
            if (crop.Peoples.Contains(people))
            {
                return good;
            }
            shared = crop.Peoples.IsEmpty && shared == Good.None ? good : shared;
        }
        return shared;
    }
}
