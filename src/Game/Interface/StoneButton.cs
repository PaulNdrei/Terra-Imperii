using Godot;

namespace Terra.Game.Interface;

/// <summary>A wide button of a menu. The arrows and Enter also work.</summary>
internal sealed partial class StoneButton : Button
{
    public StoneButton()
        : this("", "", () => { })
    {
    }

    /// <param name="key">The name for a robot, such as "menu.load".</param>
    /// <param name="text">The words.</param>
    /// <param name="press">What it does.</param>
    /// <param name="size">The size of the letters. It also decides the height.</param>
    /// <param name="isMain">The most probable choice has the color of the clay.</param>
    public StoneButton(string key, string text, Action press, int size = 19, bool isMain = false)
    {
        (Key, Text) = (key, text);
        CustomMinimumSize = new(0, size * 2.2f);
        MouseDefaultCursorShape = CursorShape.PointingHand;
        AddThemeFontOverride("font", Style.Title);
        AddThemeFontSizeOverride("font_size", size);
        var ink = isMain ? Style.Marble : Style.Ink;
        foreach (var state in (string[])["font_color", "font_hover_color", "font_pressed_color", "font_focus_color", "font_hover_pressed_color"])
        {
            AddThemeColorOverride(state, ink);
        }
        AddThemeColorOverride("font_disabled_color", new Color(Style.SoftInk, 0.6f));
        var fill = isMain ? Style.Terracotta : Style.Stone;
        AddThemeStyleboxOverride("normal", Box(fill, isMain ? Style.TerracottaDark : Style.Bronze, 2));
        AddThemeStyleboxOverride("hover", Box(isMain ? Style.TerracottaLight : Style.StoneLight, isMain ? Style.BronzeLight : Style.Terracotta, 2));
        AddThemeStyleboxOverride("pressed", Box(isMain ? Style.TerracottaDark : Style.StoneDown, Style.BronzeDark, 2));
        AddThemeStyleboxOverride("disabled", Box(new Color(fill, 0.5f), new Color(Style.Bronze, 0.5f), 1));
        AddThemeStyleboxOverride("focus", Box(new Color(fill, 0), Style.BronzeLight, 3));
        Pressed += press;
    }

    public string Key { get; }

    /// <summary>It is the chosen one of a few buttons.</summary>
    public bool IsActive
    {
        get;
        set
        {
            field = value;
            AddThemeStyleboxOverride("normal", value ? Box(Style.StoneActive, Style.Terracotta, 3) : Box(Style.Stone, Style.Bronze, 2));
        }
    }

    private static StyleBoxFlat Box(Color fill, Color border, int width)
    {
        var box = Style.Box(fill, border, 6, width);
        (box.ContentMarginLeft, box.ContentMarginRight) = (16, 16);
        return box;
    }
}
