using Godot;

namespace Terra.Game.Shell;

/// <summary>The screen parts over the world. Now it shows the name and the version.</summary>
public sealed partial class Hud : CanvasLayer
{
    public static string Version => ProjectSettings.GetSetting("application/config/version").AsString();

    public override void _Ready()
    {
        var label = new Label { Text = $"Terra Imperii {Version}", Position = new Vector2(24, 18) };
        label.AddThemeFontSizeOverride("font_size", 22);
        label.AddThemeColorOverride("font_outline_color", new Color(0.13f, 0.08f, 0.05f));
        label.AddThemeConstantOverride("outline_size", 6);
        AddChild(label);
    }
}
