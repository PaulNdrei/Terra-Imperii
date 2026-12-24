using Godot;

namespace Terra.Game.Interface;

/// <summary>A thin line that fills during a season.</summary>
internal sealed partial class SeasonBar : Control
{
    private float _share;

    public SeasonBar()
    {
        CustomMinimumSize = new(120, 5);
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public float Share
    {
        get => _share;
        set
        {
            if (Mathf.Abs(value - _share) > 0.002f)
            {
                _share = value;
                QueueRedraw();
            }
        }
    }

    public override void _Draw()
    {
        DrawStyleBox(Style.Box(Style.HollowDark, Style.Bronze, 2, 1), new Rect2(Vector2.Zero, Size));
        DrawStyleBox(Style.Box(Style.Terracotta, Style.TerracottaDark, 2, 0), new Rect2(1, 1, Mathf.Max(3, (Size.X - 2) * _share), Size.Y - 2));
    }
}
