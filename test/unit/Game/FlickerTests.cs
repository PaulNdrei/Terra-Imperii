using Godot;
using Terra.Game.Buildings;
using Terra.Game.Goods;
using Terra.Game.Land;
using Terra.Sim.Civilizations;
using Terra.Sim.Goods;
using Xunit;

namespace Terra.Game.Tests;

/// <summary>
/// The things that the code draws have no two faces in almost one plane. scripts/lib/flicker.ts does the same for the
/// models, and says where the distance comes from.
/// </summary>
public sealed class FlickerTests
{
    private const float LeastGap = 0.0049f;
    private const float LeastArea = 0.0005f;
    private const float Parallel = 0.995f;

    public static TheoryData<Good, Civilization> AllGoods => [.. GoodKinds.All.SelectMany(good =>
        Enum.GetValues<Civilization>().DistinctBy(people => GoodLooks.Of(good, people)).Select(people => (good, people)))];

    [Theory]
    [MemberData(nameof(AllGoods))]
    public void No_face_of_a_good_flickers(Good good, Civilization people)
    {
        var sculpt = new Sculpt();
        GoodLooks.Of(good, people).Draw(sculpt);
        Assert.Empty(Flickers(sculpt));
    }

    [Fact]
    public void No_face_of_the_stakes_flickers() => Assert.Empty(Flickers(Stakes.Draw(new(-4, -3, 8, 6))));

    [Fact]
    public void No_face_of_the_stairs_flickers()
    {
        var sculpt = new Sculpt();
        Masonry.Stairs(sculpt, Vector3.Zero, (_, _) => -2);
        Assert.NotEmpty(sculpt.Faces);
        Assert.Empty(Flickers(sculpt));
    }

    [Fact]
    public void Two_boxes_with_one_plane_flicker()
    {
        var sculpt = new Sculpt();
        Masonry.BoxOf(sculpt, Vector3.Zero, Vector3.One, Colors.White);
        Masonry.BoxOf(sculpt, new(0.5f, 0.5f, 0.5f), new(1.5f, 1.002f, 1.5f), Colors.Red);
        Assert.NotEmpty(Flickers(sculpt));
    }

    private static List<string> Flickers(Sculpt sculpt)
    {
        var faces = sculpt.Faces.Chunk(3).Select(corners => new Face(sculpt, corners)).Where(face => face.Area > LeastArea).ToList();
        List<string> found = [];
        for (var i = 0; i < faces.Count; i++)
        {
            foreach (var other in faces.Skip(i + 1).Where(other => other.Way.Dot(faces[i].Way) > Parallel && !other.Looks(faces[i])))
            {
                var area = Shared(faces[i], other);
                if (area > LeastArea)
                {
                    found.Add($"{area * 10_000:0} cm2 near {faces[i].Points[0]}");
                }
            }
        }
        return found;
    }

    private static float Shared(Face one, Face two)
    {
        List<Vector3> shared = [.. one.Points];
        for (var i = 0; i < 3; i++)
        {
            var from = two.Points[i];
            var inward = (two.Points[(i + 1) % 3] - from).Cross(two.Way);
            shared = Keep(shared, point => (point - from).Dot(inward));
        }
        shared = Keep(shared, point => LeastGap - (point - two.Points[0]).Dot(two.Way));
        shared = Keep(shared, point => LeastGap + (point - two.Points[0]).Dot(two.Way));
        return Enumerable.Range(1, Math.Max(0, shared.Count - 2)).Sum(i => (shared[i] - shared[0]).Cross(shared[i + 1] - shared[0]).Length() / 2);
    }

    // The part of a polygon where the value is not negative.
    private static List<Vector3> Keep(List<Vector3> points, Func<Vector3, float> value)
    {
        List<Vector3> kept = [];
        for (var i = 0; i < points.Count; i++)
        {
            var (before, point) = (points[(i + points.Count - 1) % points.Count], points[i]);
            var (from, to) = (value(before), value(point));
            if (from >= 0 != to >= 0)
            {
                kept.Add(before.Lerp(point, from / (from - to)));
            }
            if (to >= 0)
            {
                kept.Add(point);
            }
        }
        return kept;
    }

    private sealed class Face
    {
        public Face(Sculpt sculpt, int[] corners)
        {
            Points = [.. corners.Select(corner => sculpt.Points[corner])];
            _colors = [.. corners.Select(corner => sculpt.Colors[corner])];

            // In Godot, the front of a face has its corners in the order of a clock.
            var side = (Points[2] - Points[0]).Cross(Points[1] - Points[0]);
            (Area, Way) = (side.Length() / 2, side.Normalized());
        }

        private readonly Color[] _colors;

        public Vector3[] Points { get; }

        public float Area { get; }

        public Vector3 Way { get; }

        /// <summary>The same colors: nobody sees which face is in front.</summary>
        public bool Looks(Face other) => _colors.All(color => other._colors.All(color.IsEqualApprox));
    }
}
