using Godot;
using Terra.Game.Land;
using Xunit;

namespace Terra.Game.Tests;

/// <summary>A tree next to the camera has real leaves, and nobody sees when it gets them.</summary>
public sealed class TreeTests
{
    // The triangles of a wood that is as dense as the rules allow stay inside the limit of `scripts/capture.ts`.
    private const int MostNear = 4200;

    public static TheoryData<string> All => [.. Enum.GetNames<TreeShape>()];

    [Theory]
    [MemberData(nameof(All))]
    public void Only_the_nearest_detail_has_many_leaves(string name)
    {
        var shape = Enum.Parse<TreeShape>(name);
        var sizes = Enumerable.Range(0, TreeMeshes.Details).Select(detail => TreeMeshes.Shape(shape, detail).Faces.Count / 3).ToArray();
        Assert.InRange(sizes[0], 2 * sizes[1], MostNear);
        Assert.InRange(sizes[1], 0, 1000);
        Assert.InRange(sizes[2], 0, 650);
        Assert.InRange(sizes[3], 0, 110);
        Assert.InRange(sizes[4], 0, 30);
    }

    [Theory]
    [MemberData(nameof(All))]
    public void The_change_to_the_nearest_detail_keeps_the_outline_and_the_color(string name)
    {
        var shape = Enum.Parse<TreeShape>(name);
        var (near, next) = (Leaves(shape, 0), Leaves(shape, 1));
        foreach (var way in (Vector3[])[Vector3.Up, Vector3.Down, Vector3.Right, Vector3.Left, Vector3.Back, Vector3.Forward])
        {
            Assert.InRange(near.Max(face => Reach(face, way)) - next.Max(face => Reach(face, way)), -0.5f, 0.5f);
        }
        var (now, before) = (Average(near), Average(next));
        Assert.InRange(now.R - before.R, -0.05f, 0.05f);
        Assert.InRange(now.G - before.G, -0.05f, 0.05f);
        Assert.InRange(now.B - before.B, -0.05f, 0.05f);
    }

    [Fact]
    public void The_leaves_of_a_cypress_stand_and_the_ones_of_an_ash_hang()
    {
        Assert.InRange(Rise(TreeShape.Cypress), 0.9f, 1);
        Assert.InRange(Rise(TreeShape.Ash), -1, -0.3f);
    }

    // The middle direction of the leaves, from the root to the tip: 1 is up. The last points of the mesh are the leaves,
    // and the root and the tip are the first two of the four points of a pointed leaf.
    private static float Rise(TreeShape shape)
    {
        var points = TreeMeshes.Shape(shape, 0).Points;
        return Enumerable.Range(1, 300).Average(i => (points[^((i * 4) - 1)] - points[^(i * 4)]).Normalized().Y);
    }

    private static float Reach((Vector3[] Points, Color Color) face, Vector3 way) => face.Points.Max(point => point.Dot(way));

    private static List<(Vector3[] Points, Color Color)> Leaves(TreeShape shape, int detail)
    {
        var sculpt = TreeMeshes.Shape(shape, detail);
        return
        [
            .. sculpt.Faces.Chunk(3).Where(face => face.All(i => sculpt.Colors[i].A > 0.5f))
                .Select(face => (face.Select(i => sculpt.Points[i]).ToArray(), (sculpt.Colors[face[0]] + sculpt.Colors[face[1]] + sculpt.Colors[face[2]]) / 3)),
        ];
    }

    private static Color Average(List<(Vector3[] Points, Color Color)> faces)
    {
        var (sum, all) = (new Color(0, 0, 0), 0f);
        foreach (var (points, color) in faces)
        {
            var area = (points[1] - points[0]).Cross(points[2] - points[0]).Length();
            (sum, all) = (sum + (color * area), all + area);
        }
        return sum / all;
    }
}
