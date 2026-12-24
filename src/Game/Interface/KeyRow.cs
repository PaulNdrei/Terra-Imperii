using Godot;
using Terra.Play.Keys;

namespace Terra.Game.Interface;

/// <summary>One action of the page of the keys, with the key at its right side.</summary>
internal sealed partial class KeyRow : Button
{
    public KeyRow()
        : this(KeyActions.Pause, "", "", false, 0, () => { })
    {
    }

    public KeyRow(KeyAction action, string words, string key, bool isWaiting, float width, Action press)
    {
        Key = $"keys.{action.Name}";
        CustomMinimumSize = new(width, 34);
        MouseDefaultCursorShape = CursorShape.PointingHand;
        var fill = new Color("eadfc9");
        AddThemeStyleboxOverride("normal", Style.Box(fill, isWaiting ? Style.Terracotta : Style.Bronze, 5, isWaiting ? 2 : 1));
        AddThemeStyleboxOverride("hover", Style.Box(new Color("fff6e2"), Style.Terracotta, 5, 2));
        AddThemeStyleboxOverride("pressed", Style.Box(new Color("d9b98a"), Style.BronzeDark, 5, 2));
        AddThemeStyleboxOverride("focus", Style.Box(new Color(fill, 0), Style.BronzeLight, 5, 2));
        var name = Style.Text(words, Style.Body);
        name.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        var box = Style.Box(isWaiting ? Style.Terracotta : new Color(Style.Ink, 0.86f), Style.BronzeLight, 3, 1);
        box.SetContentMarginAll(2);
        box.ContentMarginLeft = box.ContentMarginRight = 9;
        var plate = Style.Quiet(new PanelContainer { SizeFlagsVertical = SizeFlags.ShrinkCenter, CustomMinimumSize = new(30, 0) });
        plate.AddThemeStyleboxOverride("panel", box);
        var letter = Style.Text(key, Style.Body, Style.Marble);
        letter.HorizontalAlignment = HorizontalAlignment.Center;
        plate.AddChild(letter);
        var row = Style.Row(8, name, plate);
        row.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        (row.OffsetLeft, row.OffsetRight) = (12, -8);
        AddChild(row);
        Pressed += press;
    }

    /// <summary>The name for a robot, such as "keys.Build".</summary>
    public string Key { get; }
}
