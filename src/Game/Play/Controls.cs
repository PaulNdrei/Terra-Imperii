using Godot;
using Terra.Game.Curtains;
using Terra.Play.Build;
using Terra.Play.Selections;
using Terra.Sim.Buildings;
using Terra.Sim.Core;

namespace Terra.Game.Play;

/// <summary>
/// The mouse over the world. Left selects and builds, right gives the sensible order. The panels get each click first,
/// so a click on a button never reaches the world.
/// </summary>
internal sealed partial class Controls(PlayState play, Pointer pointer, Placer placer, Marks marks) : Node
{
    // A shorter move of the mouse is a click with a hand that is not still.
    private const float LeastDrag = 7;
    private const float EdgeOfScreen = 3;

    private Vector2 _mouse;
    private Vector2? _leftFrom;
    private Vector2? _rightFrom;
    private bool _isOverWorld;
    private bool _hasMouse;

    /// <summary>The box that the player draws now, or null.</summary>
    public Rect2? Box => _leftFrom is { } from && play.Mode == Mode.Normal && from.DistanceTo(_mouse) >= LeastDrag
        ? new Rect2(from, _mouse - from).Abs()
        : null;

    public Aim Aim { get; private set; }

    /// <summary>The place of the pointer on the screen.</summary>
    public Vector2 Mouse => _mouse;

    public bool IsOverWorld => _isOverWorld;

    private Vector2 Ground => new(Aim.Ground.X, Aim.Ground.Z);

    // Every move, also over a panel. The place of the system mouse is not enough, because a test moves only events.
    public override void _Input(InputEvent @event)
    {
        if (@event is InputEventMouse mouse)
        {
            _hasMouse = true;
            _mouse = mouse.Position;
        }
        if (@event is InputEventMouseButton { Pressed: false, ButtonIndex: MouseButton.Left } && !IsWorldAtMouse())
        {
            // The player let go over a panel. A box still counts.
            Release(Input.IsKeyPressed(Key.Shift));
        }
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is not InputEventMouseButton click)
        {
            return;
        }
        Look();
        switch (click)
        {
            case { ButtonIndex: MouseButton.Left, Pressed: true }:
                Press(click);
                break;
            case { ButtonIndex: MouseButton.Left }:
                Release(click.ShiftPressed);
                break;
            case { ButtonIndex: MouseButton.Right, Pressed: true }:
                _rightFrom = click.Position;
                break;
            case { ButtonIndex: MouseButton.Right } when _rightFrom?.DistanceTo(click.Position) < LeastDrag * 2:
                Order();
                break;
            case { ButtonIndex: MouseButton.WheelUp or MouseButton.WheelDown, Pressed: true, CtrlPressed: true } when play.Mode == Mode.Placing:
                placer.Rotate(click.ButtonIndex == MouseButton.WheelUp ? 1 : -1);
                GetViewport().SetInputAsHandled();
                break;
        }
    }

    public override void _Process(double delta)
    {
        if (play.Mode == Mode.Leading)
        {
            marks.Hover = play.City.Hovered = 0;
            return;
        }
        _isOverWorld = _hasMouse && IsWorldAtMouse();
        Look();
        var isAiming = _isOverWorld && Box is null && play.Mode is Mode.Normal or Mode.GivingWork or Mode.Attacking;
        marks.Hover = isAiming && !IsRoad(Aim.Target) ? Aim.Target : 0;
        play.City.Hovered = marks.Hover;
        if (_isOverWorld)
        {
            placer.MoveTo(Ground);
        }
        Push((float)delta);
        Input.SetDefaultCursorShape(play.Mode switch
        {
            Mode.GivingWork or Mode.Attacking => Input.CursorShape.PointingHand,
            Mode.Placing => Input.CursorShape.Cross,
            _ => Input.CursorShape.Arrow,
        });
    }

    /// <summary>Stops the box or the drag of this moment. It is true when there was one.</summary>
    public bool Cancel()
    {
        var had = placer.IsDragging || Box is not null;
        _leftFrom = null;
        placer.End();
        return had;
    }

    private void Press(InputEventMouseButton click)
    {
        if (click.DoubleClick && play.Mode == Mode.Normal && Aim.Target != 0)
        {
            var screen = GetViewport().GetVisibleRect();
            play.Selection.SameKind(play.World, Aim.Target, pointer.In(Camera, screen), click.ShiftPressed);
            _leftFrom = null;
            return;
        }
        _leftFrom = click.Position;
        if (play.Mode == Mode.Placing && Placer.HasDrag(play.Type))
        {
            placer.Begin(Ground);
        }
    }

    private void Release(bool isShift)
    {
        if (_leftFrom is null)
        {
            return;
        }
        var box = Box;
        _leftFrom = null;
        switch (play.Mode)
        {
            case Mode.Placing:
                Build(isShift);
                break;
            case Mode.GivingWork or Mode.Attacking:
                GiveWork();
                break;
            default:
                if (box is { } area)
                {
                    play.Selection.Box(play.World, pointer.In(Camera, area), isShift);
                }
                else
                {
                    play.Selection.Click(IsRoad(Aim.Target) && isShift ? 0 : Aim.Target, isShift, Aim.Below);
                }
                break;
        }
    }

    private void Build(bool keeps)
    {
        // The last move can be newer than the picture of the building.
        placer.MoveTo(Ground);
        placer._Process(0);
        if (placer.Draft is not { } draft)
        {
            return;
        }
        var fits = draft.Fits;
        play.Build(draft, placer.Middle);
        placer.End();
        if (fits && !keeps)
        {
            play.SetMode(Mode.Normal);
        }
    }

    private void Order()
    {
        if (play.Mode is not (Mode.Normal or Mode.Menu))
        {
            if (!Cancel())
            {
                play.SetMode(Mode.Normal);
            }
            return;
        }
        GiveWork();
    }

    // The same answer for a right click and for the button "Give work".
    private void GiveWork()
    {
        var isAttack = play.Mode == Mode.Attacking;
        play.SetMode(play.Mode is Mode.GivingWork or Mode.Attacking ? Mode.Normal : play.Mode);
        var ground = new Position((int)(Aim.Ground.X * 1000), (int)(Aim.Ground.Z * 1000));
        var active = play.Selection.Active(play.World);
        if ((isAttack ? play.SmartClick.Attack(active, Aim.Target, ground) : play.SmartClick.At(active, Aim.Target, ground)) is { } response)
        {
            play.Answer(response, Ground);
        }
    }

    private void Look() => Aim = pointer.At(Camera, _mouse);

    private bool IsRoad(int target) => Kind.Of(play.World, target) is { IsBuilt: true, Type: BuildingType.Road or BuildingType.Canal };

    private Camera3D Camera => GetViewport().GetCamera3D();

    // Nothing of the interface is below the mouse.
    private bool IsWorldAtMouse() => GetViewport().GuiGetHoveredControl() is null;

    // As in other strategy games, the edge of the screen moves the camera.
    private void Push(float seconds)
    {
        var size = GetViewport().GetVisibleRect().Size;
        if (Passage.IsBusy || !_hasMouse || !DisplayServer.WindowIsFocused() || DisplayServer.WindowGetMode() == DisplayServer.WindowMode.Windowed)
        {
            return;
        }
        var way = new Vector2(
            (_mouse.X >= size.X - EdgeOfScreen ? 1 : 0) - (_mouse.X <= EdgeOfScreen ? 1 : 0),
            (_mouse.Y >= size.Y - EdgeOfScreen ? 1 : 0) - (_mouse.Y <= EdgeOfScreen ? 1 : 0));
        if (way != Vector2.Zero)
        {
            play.Camera.Push(way, seconds);
        }
    }
}
