using Godot;

namespace Terra.Game.Interface;

/// <summary>
/// Opens and closes a part of the screen with a short fade. A part that closes is still there for a moment, but it takes
/// no click, so the player already reaches the world behind it.
/// </summary>
internal sealed class Fade(Control part)
{
    private const float OpenSeconds = 0.16f;
    private const float CloseSeconds = 0.1f;
    private Tween? _tween;

    /// <summary>A reward can come and go with more time than a panel that the player asked for.</summary>
    public float Slowness { get; set; } = 1;

    public bool IsOpen
    {
        get;
        set
        {
            if (field == value)
            {
                return;
            }
            field = value;
            part.MouseBehaviorRecursive = value ? Control.MouseBehaviorRecursiveEnum.Inherited : Control.MouseBehaviorRecursiveEnum.Disabled;
            _tween?.Kill();
            _tween = part.CreateTween();
            if (value)
            {
                part.Modulate = part.Visible ? part.Modulate : Colors.Transparent;
                part.Visible = true;
                _tween.TweenProperty(part, "modulate", Colors.White, OpenSeconds * Slowness);
                return;
            }
            _tween.TweenProperty(part, "modulate", new Color(1, 1, 1, 0), CloseSeconds * Slowness);
            _tween.TweenCallback(Callable.From(() => part.Visible = false));
        }
    }
}
