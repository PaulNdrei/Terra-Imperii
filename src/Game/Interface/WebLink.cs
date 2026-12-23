using Godot;
using Terra.Game.Shell;
using Terra.Play.Words;

namespace Terra.Game.Interface;

/// <summary>A name with a line below. A click opens its page in the browser of the player.</summary>
internal sealed partial class WebLink : LinkButton
{
    private readonly string _address;

    public WebLink()
        : this("", new("", ""))
    {
    }

    /// <param name="key">The name for a robot, such as "credits.heights".</param>
    /// <param name="link">The name and the page.</param>
    /// <param name="size">The size of the letters.</param>
    /// <param name="isTitle">Letters as on a stone.</param>
    public WebLink(string key, CreditLink link, int size = 16, bool isTitle = false)
    {
        (Key, Text, _address, TooltipText) = (key, link.Name, link.Address, link.Address);
        FocusMode = FocusModeEnum.All;
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
        AddThemeFontSizeOverride("font_size", size);
        if (isTitle)
        {
            AddThemeFontOverride("font", Style.Title);
        }
        AddThemeColorOverride("font_color", Style.TerracottaDark);
        AddThemeColorOverride("font_pressed_color", Style.BronzeDark);
        foreach (var state in (string[])["font_hover_color", "font_focus_color", "font_hover_pressed_color"])
        {
            AddThemeColorOverride(state, Style.Terracotta);
        }
        var focus = Style.Box(new Color(Style.Marble, 0), Style.BronzeLight, 4, 2);
        focus.SetExpandMarginAll(3);
        AddThemeStyleboxOverride("focus", focus);
        Pressed += Open;
    }

    /// <summary>The key of the last link that somebody opened, for a robot.</summary>
    public static string Last { get; private set; } = "";

    public string Key { get; }

    private void Open()
    {
        Last = Key;

        // A test must not open a browser in front of the person.
        if (Arguments.Value("robot") is not null)
        {
            return;
        }
        if (OS.ShellOpen(_address) is not Error.Ok and var error)
        {
            GD.PushWarning($"The page {_address} did not open: {error}");
        }
    }
}
