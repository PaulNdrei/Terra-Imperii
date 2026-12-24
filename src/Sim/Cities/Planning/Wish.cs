using Terra.Sim.Diplomacy;

namespace Terra.Sim.Cities.Planning;

/// <summary>What a building does for the city. The table of its people says which building that is.</summary>
public enum Want : byte
{
    Wood,
    Stone,
    Water,
    Field,

    /// <summary>The last step from the field to the meal. The steps between are <see cref="Craft"/>.</summary>
    Meals,
    Craft,
    Shelves,
    Beds,
    Market,
    Temple,
    School,
    Wool,
    Clothes,
}

/// <summary>What a city is afraid of. Each fear goes from 0 to 100.</summary>
public enum Fear : byte
{
    None,

    /// <summary>The food will not last until the next harvest.</summary>
    Hunger,

    /// <summary>The logs will not last for the fires and the next sites.</summary>
    Cold,

    /// <summary>The camps have few trees left.</summary>
    BareForest,

    /// <summary>The next sites will wait for stone.</summary>
    NoStone,

    /// <summary>A new family finds no bed.</summary>
    FullHomes,

    /// <summary>People walk far for water.</summary>
    FarWater,
}

/// <summary>
/// One row of the wishes of a city. The plan reads only these numbers, so a new building needs a row and no new code.
/// </summary>
/// <param name="want">What the city wants.</param>
/// <param name="points">How much the city wants it when one is missing and nobody is afraid.</param>
public sealed class Wish(Want want, int points)
{
    public Want Want => want;

    public int Points => points;

    /// <summary>The city wants none before it has so many people.</summary>
    public int From { get; init; }

    /// <summary>For so many people there is one more of them. With 0, one is enough.</summary>
    public int PeopleForOne { get; init; }

    /// <summary>These points come on top while the city has none at all.</summary>
    public int First { get; init; }

    /// <summary>A city with this trait wants it more, and earlier.</summary>
    public Trait Taste { get; init; }

    public Fear Fear { get; init; }

    /// <summary>The points on top when the fear is 100.</summary>
    public int FearPoints { get; init; }

    /// <summary>From this fear on, the city wants one more than usual. With 0, never.</summary>
    public int MoreFrom { get; init; }
}
