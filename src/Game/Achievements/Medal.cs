using Godot;
using Terra.Game.Interface;

namespace Terra.Game.Achievements;

/// <summary>A gold medal with a wreath of laurel, or an empty place of stone for one that is still missing.</summary>
internal sealed partial class Medal : Control
{
    private const int Leaves = 9;
    private readonly bool _isDone;

    public Medal()
        : this(40, true)
    {
    }

    public Medal(float size, bool isDone)
    {
        _isDone = isDone;
        CustomMinimumSize = new(size, size);
        PivotOffset = new(size / 2, size / 2);
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
        SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        Style.Quiet(this);
    }

    public override void _Draw()
    {
        var middle = Size / 2;
        var unit = Mathf.Min(Size.X, Size.Y) / 40;
        if (!_isDone)
        {
            DrawCircle(middle, 12 * unit, new Color(Style.MarbleShade, 0.9f), true, -1, true);
            DrawArc(middle, 12 * unit, 0, Mathf.Tau, 32, new Color(Style.Bronze, 0.6f), 1.4f * unit, true);
            return;
        }
        Laurel(middle, unit);
        DrawCircle(middle, 11.5f * unit, Style.BronzeDark, true, -1, true);
        DrawCircle(middle, 10.3f * unit, Style.BronzeLight, true, -1, true);
        DrawArc(middle, 8.2f * unit, 0, Mathf.Tau, 32, Style.Bronze, unit, true);
        DrawColoredPolygon(Star(middle, 6.4f * unit), Style.TerracottaDark);
    }

    // Two branches begin at the bottom and are open at the top.
    private void Laurel(Vector2 middle, float unit)
    {
        foreach (var side in (float[])[-1, 1])
        {
            for (var i = 0; i < Leaves; i++)
            {
                var angle = (Mathf.Pi / 2) + (side * (0.25f + (i * 0.27f)));
                var way = Vector2.FromAngle(angle);
                var along = way.Orthogonal() * -side;
                var root = middle + (way * 14.5f * unit);
                var tip = root + (((along * 5.4f) + (way * (i % 2 == 0 ? 2.6f : -0.6f))) * unit);
                var wide = (tip - root).Orthogonal().Normalized() * 1.7f * unit;
                var half = root.Lerp(tip, 0.45f);
                DrawColoredPolygon([root, half + wide, tip, half - wide], i % 2 == 0 ? Style.Good : Style.Good.Darkened(0.18f));
            }
        }
    }

    private static Vector2[] Star(Vector2 middle, float size) =>
        [.. Enumerable.Range(0, 10).Select(i => middle + (Vector2.FromAngle((i * Mathf.Pi / 5) - (Mathf.Pi / 2)) * (i % 2 == 0 ? size : size * 0.45f)))];
}
