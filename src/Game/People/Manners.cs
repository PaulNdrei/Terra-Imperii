namespace Terra.Game.People;

/// <summary>The own way of a person to move. The names are those of the rows in `art/people/moves/gait.py` and `stand.py`.</summary>
/// <param name="Walk">The walk, also with a load or a long tool.</param>
/// <param name="Rest">How the person stands, talks, sits and runs.</param>
internal readonly record struct Manner(string Walk, string Rest);

/// <summary>Which people use which version. The number of a person chooses, so a person keeps the same walk until the age changes it.</summary>
internal static class Manners
{
    private static readonly Manner[] Men = [new("ManCalm", "Man"), new("ManQuick", "Man"), new("ManHeavy", "Man")];
    private static readonly Manner[] Women = [new("WomanCalm", "Woman"), new("WomanQuick", "Woman"), new("WomanProud", "Woman")];
    private static readonly Manner[] Children = [new("Child", "Child")];
    private static readonly Manner[] Old = [new("Old", "Old")];

    public static IEnumerable<Manner> All => [.. Men, .. Women, .. Children, .. Old];

    public static Manner Of(Figure figure, int id)
    {
        var ways = figure switch
        {
            Figure.Man => Men,
            Figure.Woman => Women,
            Figure.Boy or Figure.Girl => Children,
            Figure.OldMan or Figure.OldWoman => Old,
            _ => throw new NotSupportedException($"{figure} has no walk."),
        };

        // Not the same steps as in `Chance`, or the people of one walk would also begin at the same moment.
        var spot = ((uint)id * 3242174889u) >> 16;
        return ways[(int)((spot * (uint)ways.Length) >> 16)];
    }

    /// <summary>
    /// The moment of a walk where a person begins, from 0 to 0.5. A foot lands at 0 and at 0.5, so two persons with near
    /// numbers never step together.
    /// </summary>
    public static float FirstStep(float chance) => chance * 0.5f;
}
