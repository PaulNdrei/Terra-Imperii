using Godot;

namespace Terra.Game.Saves;

/// <summary>How a menu comes and goes.</summary>
internal abstract partial class MenuLayer
{
    private const float OpenSeconds = 0.16f;
    private const float CloseSeconds = 0.12f;
    private Tween? _fade;

    /// <summary>
    /// Opens or closes the menu with a short fade. A menu that closes is still on the screen for a moment, but it takes no
    /// key and no click, and the city already goes on.
    /// </summary>
    public bool IsOpen
    {
        get;
        protected set
        {
            if (field == value)
            {
                return;
            }
            field = value;
            _all.MouseBehaviorRecursive = value ? Control.MouseBehaviorRecursiveEnum.Inherited : Control.MouseBehaviorRecursiveEnum.Disabled;
            _fade?.Kill();
            _fade = CreateTween();
            if (value)
            {
                _all.Modulate = Visible ? _all.Modulate : Colors.Transparent;
                Visible = true;
                _fade.TweenProperty(_all, "modulate", Colors.White, OpenSeconds);
                return;
            }
            GetViewport().GuiReleaseFocus();
            _fade.TweenProperty(_all, "modulate", new Color(1, 1, 1, 0), CloseSeconds);
            _fade.TweenCallback(Callable.From(() => Visible = false));
        }
    } = true;
}
