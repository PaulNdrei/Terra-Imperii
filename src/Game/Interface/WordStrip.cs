using Godot;

namespace Terra.Game.Interface;

/// <summary>
/// Words over the world: a message, the pause, or the keys of a led body. The dark strip makes them easy to read over
/// bright grass and over snow, and it never looks like a panel with buttons.
/// </summary>
internal sealed partial class WordStrip : PanelContainer
{
    private const float Strength = 0.66f;
    private readonly Label _label;

    public WordStrip()
        : this(15)
    {
    }

    public WordStrip(int size, bool isTitle = false)
    {
        var box = Style.Box(new Color(Style.Ink, Strength), new Color(Style.BronzeLight, 0.35f), 7);
        (box.ContentMarginLeft, box.ContentMarginRight, box.ContentMarginTop, box.ContentMarginBottom) = (14, 14, 4, 5);
        AddThemeStyleboxOverride("panel", box);
        _label = Style.Text("", size, Style.Marble, isTitle);
        _label.HorizontalAlignment = HorizontalAlignment.Center;
        AddChild(_label);
        Style.Quiet(this);
        Visible = false;
    }

    /// <summary>No words, no strip.</summary>
    public string Text
    {
        get => _label.Text;
        set
        {
            if (_label.Text == value)
            {
                return;
            }
            _label.Text = value;
            Visible = value.Length > 0;
            ResetSize();
        }
    }
}
