using Godot;

namespace Terra.Game.Camera;

/// <summary>
/// The camera of the strategy view. WASD or the arrows move it, Q and E turn it, the wheel zooms,
/// and the middle button turns and tilts it.
/// </summary>
public sealed partial class StrategyCamera : Node3D
{
    private const float NearestZoom = 6f;
    private const float FarthestZoom = 320f;
    private const float Snap = 14f;

    private readonly Camera3D _camera = new() { Fov = 42, Near = 0.2f, Far = 1800 };
    private Vector3 _focus = new(10, 4, 10);
    private float _zoom = 95f;
    private float _turn = 0.7f;
    private float _tilt = 0.62f;
    private Vector3 _shownFocus;
    private Vector3 _shownView;

    private Vector3 View => new(_turn, _tilt, Mathf.Log(_zoom));

    public override void _Ready()
    {
        AddChild(_camera);
        (_shownFocus, _shownView) = (_focus, View);
        Place();
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        switch (@event)
        {
            case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelUp }:
                _zoom = Mathf.Max(NearestZoom, _zoom * 0.88f);
                break;
            case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelDown }:
                _zoom = Mathf.Min(FarthestZoom, _zoom / 0.88f);
                break;
            case InputEventMouseMotion motion when (motion.ButtonMask & MouseButtonMask.Middle) != 0:
                _turn -= motion.Relative.X * 0.005f;
                _tilt = Mathf.Clamp(_tilt + (motion.Relative.Y * 0.004f), 0.12f, 1.45f);
                break;
        }
    }

    public override void _Process(double delta)
    {
        var step = (float)delta;
        static float Axis(Key more, Key less) => (Input.IsPhysicalKeyPressed(more) ? 1 : 0) - (Input.IsPhysicalKeyPressed(less) ? 1 : 0);
        var side = Mathf.Clamp(Axis(Key.D, Key.A) + Axis(Key.Right, Key.Left), -1, 1);
        var back = Mathf.Clamp(Axis(Key.S, Key.W) + Axis(Key.Down, Key.Up), -1, 1);
        _turn += Axis(Key.E, Key.Q) * 1.8f * step;
        _focus += new Vector3(side, 0, back).Rotated(Vector3.Up, _turn) * _zoom * 0.9f * step;
        var blend = 1 - Mathf.Exp(-Snap * step);
        _shownFocus = _shownFocus.Lerp(_focus, blend);
        _shownView = _shownView.Lerp(View, blend);
        Place();
    }

    private void Place()
    {
        var direction = Basis.FromEuler(new Vector3(-_shownView.Y, _shownView.X, 0)).Z;
        _camera.Position = _shownFocus + (direction * Mathf.Exp(_shownView.Z));
        _camera.LookAt(_shownFocus);
    }
}
