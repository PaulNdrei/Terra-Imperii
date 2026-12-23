using Godot;

namespace Terra.Game.Interface;

/// <summary>A line of bronze with a knob of clay, from 0 to 100. The arrows of the keyboard move it too.</summary>
internal sealed partial class StoneSlider : HSlider
{
    private const float High = 30;
    private const float Knob = 10;

    public StoneSlider()
        : this("", 0)
    {
    }

    /// <param name="key">The name for a robot.</param>
    /// <param name="value">The value at the start.</param>
    public StoneSlider(string key, int value)
    {
        Key = key;
        (MinValue, MaxValue, Step, Value) = (0, 100, 5, value);
        CustomMinimumSize = new(240, High);
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
        MouseDefaultCursorShape = CursorShape.PointingHand;

        // The wheel would change it by accident.
        Scrollable = false;
        var nothing = new StyleBoxEmpty();
        foreach (var box in (string[])["slider", "grabber_area", "grabber_area_highlight", "focus"])
        {
            AddThemeStyleboxOverride(box, nothing);
        }

        // The mouse counts from the middle of the picture, so an empty one with the size of the knob keeps the place.
        var empty = ImageTexture.CreateFromImage(Image.CreateEmpty((int)Knob * 2, (int)Knob * 2, false, Image.Format.Rgba8));
        foreach (var icon in (string[])["grabber", "grabber_highlight", "grabber_disabled"])
        {
            AddThemeIconOverride(icon, empty);
        }
        ValueChanged += _ => QueueRedraw();
        FocusEntered += QueueRedraw;
        FocusExited += QueueRedraw;
    }

    public string Key { get; }

    public override void _Draw()
    {
        var middle = Size.Y / 2;
        var at = Knob + ((Size.X - (Knob * 2)) * (float)(Value / MaxValue));
        DrawStyleBox(Style.Box(new Color("cbb994"), Style.Bronze, 4, 1), new Rect2(0, middle - 4, Size.X, 8));
        DrawStyleBox(Style.Box(Style.Terracotta, Style.TerracottaDark, 4, 1), new Rect2(0, middle - 4, Mathf.Max(at, 8), 8));
        DrawCircle(new(at, middle), Knob, Style.BronzeDark, true, -1, true);
        DrawCircle(new(at, middle), Knob - 1.5f, HasFocus() ? Style.BronzeLight : Style.Marble, true, -1, true);
        DrawCircle(new(at, middle), 3.5f, Style.Terracotta, true, -1, true);
    }
}
