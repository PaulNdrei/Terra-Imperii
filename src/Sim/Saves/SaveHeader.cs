namespace Terra.Sim.Saves;

/// <summary>What the list of saves shows. It has nothing about the computer or the name of the player.</summary>
public sealed record SaveHeader
{
    /// <summary>The number of the format of the world. See <see cref="SaveSteps"/>.</summary>
    public int Format { get; init; }

    /// <summary>A random number that all saves of one city share. The turning files of two cities never mix.</summary>
    public long City { get; init; }

    /// <summary>The version of the game.</summary>
    public string Version { get; init; } = "";

    /// <summary>The seconds since 1970, in UTC.</summary>
    public long SavedAt { get; init; }

    /// <summary>The seconds that the player played this game.</summary>
    public long Played { get; init; }

    public int People { get; init; }

    /// <summary>Where the camera was, and the hints that are done. The rules do not know them.</summary>
    public string View { get; init; } = "";

    public string Hints { get; init; } = "";

    /// <summary>The speed of the time, or 0 for a pause.</summary>
    public int Speed { get; init; }
}

public enum SaveProblem
{
    /// <summary>The file is not whole, or it is not a save.</summary>
    Damaged,

    /// <summary>A newer version of the game wrote it.</summary>
    Newer,
}

public sealed class SaveException(SaveProblem problem, Exception? cause = null) : Exception($"The save is not good: {problem}.", cause)
{
    public SaveProblem Problem => problem;
}

/// <summary>
/// An array with one number for each value of an enum. The save writes the names, so a new good in the middle of the list
/// does not change what an old save has.
/// </summary>
[AttributeUsage(AttributeTargets.Field)]
internal sealed class ByNameAttribute(Type names) : Attribute
{
    public Type Names => names;
}
