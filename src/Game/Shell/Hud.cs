using Godot;

namespace Terra.Game.Shell;

/// <summary>The screen parts over the world: the name with the version, and short messages.</summary>
public sealed partial class Hud : CanvasLayer
{
    private const float MessageSeconds = 5;
    private const float MessagePlace = -48;
    private readonly Label _message = Text("", MessagePlace + 4, 16);
    private Tween? _fade;

    public static string Version => ProjectSettings.GetSetting("application/config/version").AsString();

    public override void _Ready()
    {
        // The mute keys work during a pause, so their message must also appear and go away then.
        ProcessMode = ProcessModeEnum.Always;
        Visible &= Arguments.HasPanels;
        AddChild(Text($"Terra Imperii {Version}", -22, 12));
        AddChild(_message);
    }

    /// <summary>The height of the panels that lie in the way of a message, or 0.</summary>
    public static float Below { get; set; }

    public override void _Process(double delta) =>
        (_message.OffsetTop, _message.OffsetBottom) = (MessagePlace - Below, MessagePlace - Below + 22);

    /// <summary>Shows a short text for some seconds. A new text replaces the old one.</summary>
    public void Say(string text)
    {
        _fade?.Kill();
        _message.Text = text;
        _message.Modulate = Colors.White;
        _fade = CreateTween();
        _fade.TweenInterval(MessageSeconds);
        _fade.TweenProperty(_message, "modulate:a", 0f, 1f);
    }

    // At the bottom, in the middle. The panels of the play have the other places.
    private static Label Text(string text, float place, int size)
    {
        var label = new Label { Text = text, HorizontalAlignment = HorizontalAlignment.Center, MouseFilter = Control.MouseFilterEnum.Ignore };
        label.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.BottomWide);
        (label.OffsetTop, label.OffsetBottom) = (place - 4, place + 18);
        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_outline_color", new Color(0.13f, 0.08f, 0.05f));
        label.AddThemeConstantOverride("outline_size", 6);
        return label;
    }
}
