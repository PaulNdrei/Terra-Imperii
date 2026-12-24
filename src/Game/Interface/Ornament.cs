using Godot;
using Terra.Game.Shell;
using Terra.Play.Civilizations;

namespace Terra.Game.Interface;

/// <summary>A short row of the old pattern of the civilization, beside the title of a page. A page has one.</summary>
internal sealed partial class Ornament : Control
{
    private const int Most = 9;
    private const float Unit = 2.6f;

    public Ornament()
    {
        Style.Quiet(this);
        CustomMinimumSize = new(0, 7 * Unit);
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
    }

    public override void _Draw()
    {
        switch (CityLook.Kind.Frame)
        {
            case Frame.Meander:
                Meander();
                break;
            default:
                throw new NotSupportedException($"{CityLook.Kind.Frame} has no drawing.");
        }
    }

    // A row of hooks on one line, as on the edge of a Greek or Roman floor.
    private void Meander()
    {
        const float period = 7 * Unit;
        var count = Mathf.Min(Most, Mathf.FloorToInt((Size.X - 24) / period));
        if (count < 3)
        {
            return;
        }
        var left = Size.X - (count * period) - 1;
        var color = new Color(Style.Bronze, 0.85f);
        Vector2 At(int turn, float x, float y) => new(left + (turn * period) + (x * Unit), 1 + (y * Unit));
        for (var turn = 0; turn < count; turn++)
        {
            DrawPolyline([At(turn, 0, 6), At(turn, 0, 0), At(turn, 5, 0), At(turn, 5, 4), At(turn, 2, 4), At(turn, 2, 2), At(turn, 3.4f, 2)], color, 1.3f, true);
        }
        DrawLine(At(0, 0, 6), At(count, 0, 6), color, 1.3f, true);
    }
}
