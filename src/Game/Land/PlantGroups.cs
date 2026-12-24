using Godot;

namespace Terra.Game.Land;

/// <summary>One plant or stone of a group.</summary>
/// <param name="Place">Where it stands, in metres.</param>
/// <param name="Size">1 is the largest one of the group. The ones at its side are smaller.</param>
/// <param name="Number">0 is the first one, in the middle.</param>
internal readonly record struct Member(Vector2 Place, float Size, int Number);

/// <summary>
/// Places in natural groups: one large thing with smaller ones around it, and empty ground between two groups. A chance for
/// each square of a grid would show the rows of that grid on a hill, where almost each square has a stone.
/// </summary>
internal static class PlantGroups
{
    /// <summary>The side of the area where one group can begin.</summary>
    public const float Slot = 7;

    // A group is longer than wide.
    private const float Stretch = 1.5f;

    /// <summary>The farthest member from the area where its group begins.</summary>
    public const float Most = 5 * Stretch;

    /// <param name="column">The area of the group, from west to east.</param>
    /// <param name="row">The area of the group, from north to south.</param>
    /// <param name="layer">Another number gives other groups in the same place.</param>
    /// <param name="chance">How likely a group is at a place, from 0 to 1.</param>
    /// <param name="count">The least and the most members.</param>
    /// <param name="reach">The usual distance from the middle to the side, at most 5 metres.</param>
    public static IEnumerable<Member> Of(int column, int row, int layer, Func<Vector2, float> chance, (int Least, int Most) count, float reach)
    {
        float Any(int number, int what) => SoftNoise.Hash((column * 31) + number, (row * 17) - number, layer + what);
        var middle = new Vector2(column + Any(0, 0), row + Any(0, 1)) * Slot;
        if (Any(0, 2) >= chance(middle))
        {
            yield break;
        }
        yield return new(middle, 1, 0);
        var turn = Any(0, 3) * Mathf.Tau;
        var most = count.Least + (int)(Any(0, 4) * (count.Most - count.Least + 1));
        for (var i = 1; i < most; i++)
        {
            // The hash is a distance and not an area, so the members are close in the middle and rare at the side.
            var away = 0.16f + (0.84f * Any(i, 5));
            var way = Vector2.Right.Rotated(Any(i, 6) * Mathf.Tau) * new Vector2(Stretch, 1 / Stretch) * away * reach;
            yield return new(middle + way.Rotated(turn), Mathf.Lerp(0.78f, 0.34f, away) * (0.8f + (0.4f * Any(i, 7))), i);
        }
    }
}
