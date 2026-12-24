namespace Terra.Game.People;

/// <summary>The own way of a person to move. The names are those of the rows in `art/people/moves/gait.py` and `stand.py`.</summary>
/// <param name="Walk">The walk, also with a load or a long tool.</param>
/// <param name="Rest">How the person stands, talks, sits and runs, also with a load or a long tool.</param>
/// <param name="Steps">The most steps in a second that look calm. Above it, the walk goes softly to the run, which has longer steps.</param>
internal readonly record struct Manner(string Walk, string Rest, float Steps);

/// <summary>Which people use which version. The number of a person chooses, so a person keeps the same walk until the age changes it.</summary>
internal static class Manners
{
    private static readonly Manner[] Men = [new("ManCalm", "Man", 3.5f), new("ManQuick", "Man", 3.5f), new("ManHeavy", "Man", 3.5f)];
    private static readonly Manner[] Women = [new("WomanCalm", "Woman", 3.5f), new("WomanQuick", "Woman", 3.5f), new("WomanProud", "Woman", 3.5f)];
    private static readonly Manner[] Children = [new("Child", "Child", 4.2f)];
    private static readonly Manner[] Old = [new("Old", "Old", 3)];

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

    /// <summary>How much of the run a person needs at a speed, from 0 (only the walk) to 1.</summary>
    /// <param name="pace">Metres in a second, for a person of the height of the model.</param>
    /// <param name="walk">The metres of one turn of the walk, which has two steps.</param>
    /// <param name="run">The same of the run.</param>
    /// <param name="steps">The most steps in a second.</param>
    public static float Hurry(float pace, float walk, float run, float steps) => Math.Clamp(((2 * pace / steps) - walk) / (run - walk), 0, 1);

    /// <summary>
    /// The moment of a walk where a person begins, from 0 to 0.5. A foot lands at 0 and at 0.5, so two persons with near
    /// numbers never step together.
    /// </summary>
    public static float FirstStep(float chance) => chance * 0.5f;
}
