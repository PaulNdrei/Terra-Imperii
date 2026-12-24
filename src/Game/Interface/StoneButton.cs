using Godot;

namespace Terra.Game.Interface;

/// <summary>A wide button of a menu. The arrows and Enter also work. <see cref="ButtonGround"/> draws its states.</summary>
internal sealed partial class StoneButton : Button
{
    private readonly ButtonGround _ground;

    public StoneButton()
        : this("", "", () => { })
    {
    }

    /// <param name="key">The name for a robot, such as "menu.load".</param>
    /// <param name="text">The words.</param>
    /// <param name="press">What it does.</param>
    /// <param name="size">The size of the letters. It also decides the height.</param>
    /// <param name="isMain">The most probable choice has the color of the clay.</param>
    public StoneButton(string key, string text, Action press, int size = Style.Part, bool isMain = false)
        : this(key, text, press, size, isMain ? ButtonKind.Main : ButtonKind.Plain)
    {
    }

    public StoneButton(string key, string text, Action press, int size, ButtonKind kind, float radius = Style.Round)
    {
        (Key, Text) = (key, text);
        CustomMinimumSize = new(0, Mathf.Round(size * 1.75f));
        MouseDefaultCursorShape = CursorShape.PointingHand;
        AddThemeFontOverride("font", Style.TitleOf(size));
        AddThemeFontSizeOverride("font_size", size);
        var ink = kind switch { ButtonKind.Main => Style.StoneLight, ButtonKind.Quiet => Style.TerracottaDark, _ => Style.Ink };
        foreach (var state in (string[])["font_color", "font_hover_color", "font_pressed_color", "font_focus_color", "font_hover_pressed_color"])
        {
            AddThemeColorOverride(state, ink);
        }
        AddThemeColorOverride("font_disabled_color", new Color(Style.SoftInk, 0.65f));
        Pad(14);
        AddThemeStyleboxOverride("focus", new StyleBoxEmpty());
        _ground = new(this, kind, radius);
        Pressed += press;
        MouseEntered += () => TipLayer.Show(Disabled && Why.Length > 0 ? () => new(Why) : null, this);
        MouseExited += () => TipLayer.Show(null, this);
    }

    public string Key { get; }

    /// <summary>Why the button is not possible now. The mouse shows it.</summary>
    public string Why { get; set; } = "";

    /// <summary>The words begin exactly at the left edge, in line with the texts above and below.</summary>
    public bool IsFlush
    {
        init
        {
            Pad(value ? 0 : 14);
            _ground.OffsetLeft = value ? -10 : 0;
        }
    }

    /// <summary>It is the chosen one of a few buttons.</summary>
    public bool IsActive
    {
        get => _ground.IsActive;
        set => _ground.IsActive = value;
    }

    // The words go down with the button. The title font stands a little low in its line.
    private void Pad(float left)
    {
        foreach (var state in (string[])["normal", "hover", "pressed", "disabled"])
        {
            var isDown = state == "pressed";
            AddThemeStyleboxOverride(state, new StyleBoxEmpty { ContentMarginLeft = left, ContentMarginRight = 14, ContentMarginTop = isDown ? 2 : 0, ContentMarginBottom = isDown ? 0 : 2 });
        }
    }
}
