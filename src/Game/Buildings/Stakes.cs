using Godot;
using Terra.Game.Land;

namespace Terra.Game.Buildings;

/// <summary>The first mark of a building site: a stake at each corner and a rope between them.</summary>
internal static class Stakes
{
    private const float Tall = 0.85f;
    private static readonly Color Wood = new("b98a55");
    private static readonly Color Rope = new("efe3c2");

    public static ArrayMesh Around(Rect2 ground) => Draw(ground).Build();

    public static Sculpt Draw(Rect2 ground)
    {
        var sculpt = new Sculpt();
        var inner = ground.Grow(-0.25f);
        Vector2[] corners = [inner.Position, new(inner.End.X, inner.Position.Y), inner.End, new(inner.Position.X, inner.End.Y)];
        for (var side = 0; side < 4; side++)
        {
            var (from, to) = (corners[side], corners[(side + 1) % 4]);
            var count = Mathf.Max(1, Mathf.RoundToInt(from.DistanceTo(to) / 3));
            for (var i = 0; i < count; i++)
            {
                var (a, b) = (from.Lerp(to, (float)i / count), from.Lerp(to, (i + 1f) / count));
                sculpt.Tube(new(a.X, -0.3f, a.Y), new(a.X + 0.03f, Tall, a.Y), 0.06f, 0.045f, 5, Wood.Darkened(0.2f), Wood);
                var knot = Tall - 0.14f;
                var middle = new Vector3((a.X + b.X) / 2, knot - 0.11f, (a.Y + b.Y) / 2);
                sculpt.Tube(new(a.X, knot, a.Y), middle, 0.018f, 0.018f, 3, Rope, Rope);
                sculpt.Tube(middle, new(b.X, knot, b.Y), 0.018f, 0.018f, 3, Rope, Rope);
            }
        }
        return sculpt;
    }
}
