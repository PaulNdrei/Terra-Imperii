using Godot;
using Terra.Game.Interface;
using Terra.Play.Panels;

namespace Terra.Game.Shell;

/// <summary>The screen parts over the world: short messages.</summary>
public sealed partial class Hud : CanvasLayer
{
    private const float MessageSeconds = 5;
    private const float Edge = 18;
    private const float Around = 8;
    private readonly WordStrip _message = new(16);
    private Tween? _fade;
    private static Hud? _current;

    public static string Version => ProjectSettings.GetSetting("application/config/version").AsString();

    /// <summary>The name with the version, for the two menus. A player looks there for it before a report or a shared game.</summary>
    public static string NameWithVersion => $"Terra Imperii {Version}";

    public override void _Ready()
    {
        // The mute keys work during a pause, so their message must also appear and go away then.
        ProcessMode = ProcessModeEnum.Always;
        _current = this;
        Visible &= Arguments.HasPanels;
        AddChild(_message);
    }

    /// <summary>The panels at the bottom. A message stands above the ones that it would touch.</summary>
    public static IReadOnlyList<PanelBox> Panels { get; set; } = [];

    /// <summary>The right end of an open page that reaches down to the message, or 0. The message stands beside it.</summary>
    public static float PageEnd { get; set; }

    /// <summary>The same as <see cref="Say"/>, for a part outside of the scene.</summary>
    public static void Tell(string text) => _current?.Say(text);

    public override void _ExitTree() => _current = _current == this ? null : _current;

    public override void _Process(double delta) => Place();

    // At the bottom, in the middle. The panels of the play have the other places.
    private void Place()
    {
        var screen = _message.GetViewportRect().Size;
        _message.FitIn(screen.X - PageEnd - (2 * Around));
        var middle = (screen.X - _message.Size.X) / 2;
        var left = WordPlace.Beside(screen.X, _message.Size.X, PageEnd + Around, screen.X - Around) ?? middle;
        var below = WordPlace.Below(screen.Y, left - Around, left + _message.Size.X + Around, Panels);
        _message.GoTo(new(left, screen.Y - _message.Size.Y - (below > 0 ? below + Around : Edge)));
    }

    /// <summary>Shows a short text for some seconds. A new text replaces the old one.</summary>
    public void Say(string text)
    {
        _fade?.Kill();
        _message.Text = text;
        _message.Modulate = Colors.White;
        Place();
        _fade = CreateTween();
        _fade.TweenInterval(MessageSeconds);
        _fade.TweenProperty(_message, "modulate:a", 0f, 1f);
    }
}
