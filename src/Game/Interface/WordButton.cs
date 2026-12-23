using Godot;

namespace Terra.Game.Interface;

/// <summary>A button with words and other small parts, such as an answer with its result.</summary>
internal sealed partial class WordButton : PanelContainer
{
    private readonly Action _press;
    private readonly bool _isOff;
    private bool _isHovered;
    private bool _isDown;

    public WordButton()
        : this(new Control(), () => { })
    {
    }

    /// <param name="inside">What the button shows.</param>
    /// <param name="press">What a click does.</param>
    /// <param name="isOff">The player can read it, but not press it.</param>
    public WordButton(Control inside, Action press, bool isOff = false)
    {
        (_press, _isOff) = (press, isOff);
        FocusMode = FocusModeEnum.None;
        MouseDefaultCursorShape = isOff ? CursorShape.Arrow : CursorShape.PointingHand;
        AddChild(inside);
        Paint();
        MouseEntered += () => Set(true, false);
        MouseExited += () => Set(false, false);
    }

    public override void _GuiInput(InputEvent @event)
    {
        if (@event is not InputEventMouseButton click)
        {
            return;
        }
        AcceptEvent();
        if (click.ButtonIndex != MouseButton.Left || _isOff)
        {
            return;
        }
        var isClick = _isDown && !click.Pressed;
        Set(_isHovered, click.Pressed);
        if (isClick)
        {
            _press();
        }
    }

    private void Set(bool isHovered, bool isDown)
    {
        (_isHovered, _isDown) = (isHovered, isDown);
        Paint();
    }

    private void Paint()
    {
        var fill = _isOff ? new Color(Style.MarbleShade, 0.5f) : _isDown ? new Color("d9b98a") : _isHovered ? new Color("fff6e2") : new Color("eadfc9");
        var box = Style.Box(fill, _isOff ? new Color(Style.Bronze, 0.5f) : _isHovered ? Style.Terracotta : Style.Bronze, 6, 2);
        box.SetContentMarginAll(5);
        box.ContentMarginLeft = box.ContentMarginRight = 11;
        AddThemeStyleboxOverride("panel", box);
        Modulate = _isOff ? new Color(1, 1, 1, 0.75f) : Colors.White;
    }
}
