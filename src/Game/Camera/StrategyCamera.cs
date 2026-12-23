using System.Globalization;
using Godot;
using Terra.Game.Land;

namespace Terra.Game.Camera;

/// <summary>What the camera looks at: a place in metres, the distance to it, and two angles in radians.</summary>
public readonly record struct CameraView(float X, float Z, float Zoom, float Turn, float Tilt)
{
    /// <summary>Reads "x,z,zoom,turn,tilt", with the angles in degrees.</summary>
    public static CameraView Parse(string text)
    {
        var parts = text.Split(',').Select(part => float.Parse(part, CultureInfo.InvariantCulture)).ToArray();
        return parts.Length == 5
            ? new(parts[0], parts[1], parts[2], Mathf.DegToRad(parts[3]), Mathf.DegToRad(parts[4]))
            : throw new FormatException("A view needs five numbers: x,z,zoom,turn,tilt.");
    }
}

/// <summary>
/// The camera of the strategy view. WASD or the arrows move it, Q and E turn it, the wheel zooms,
/// and the middle button turns and tilts it.
/// </summary>
public sealed partial class StrategyCamera(LandView land, CameraView start) : Node3D
{
    private const float NearestZoom = 4f;
    private const float FarthestZoom = 900f;
    private const float LowestTilt = 0.02f;
    private const float Snap = 14f;

    /// <summary>The camera never goes nearer to the ground than this.</summary>
    private const float EyeHeight = 1.6f;

    /// <summary>False while the letters mean something else, such as the buildings of a menu. The arrows always work.</summary>
    public bool HasLetters { get; set; } = true;

    private readonly Camera3D _camera = new() { Fov = 42, Near = 0.2f, Far = 9000 };
    private Vector2 _focus = new(start.X, start.Z);
    private float _zoom = start.Zoom;
    private float _turn = start.Turn;
    private float _tilt = start.Tilt;
    private Vector3 _shownFocus;
    private Vector3 _shownView;

    private Vector3 View => new(_turn, _tilt, Mathf.Log(_zoom));

    private Vector3 Focus => new(_focus.X, land.SurfaceAt(_focus.X, _focus.Y) + Mathf.Min(EyeHeight, 20 / _zoom), _focus.Y);

    public override void _Ready()
    {
        AddChild(_camera);
        (_shownFocus, _shownView) = (Focus, View);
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
                _tilt = Mathf.Clamp(_tilt + (motion.Relative.Y * 0.004f), LowestTilt, 1.45f);
                break;
        }
    }

    public override void _Process(double delta)
    {
        var step = (float)delta;
        static float Axis(Key more, Key less) => (Input.IsPhysicalKeyPressed(more) ? 1 : 0) - (Input.IsPhysicalKeyPressed(less) ? 1 : 0);
        var letters = HasLetters ? 1 : 0;
        var side = Mathf.Clamp((letters * Axis(Key.D, Key.A)) + Axis(Key.Right, Key.Left), -1, 1);
        var back = Mathf.Clamp((letters * Axis(Key.S, Key.W)) + Axis(Key.Down, Key.Up), -1, 1);
        _turn += letters * Axis(Key.E, Key.Q) * 1.8f * step;
        var move = new Vector3(side, 0, back).Rotated(Vector3.Up, _turn) * _zoom * 0.9f * step;
        _focus = (_focus + new Vector2(move.X, move.Z)).Clamp(Vector2.Zero, Vector2.One * land.MapSize);
        var blend = 1 - Mathf.Exp(-Snap * step);
        _shownFocus = _shownFocus.Lerp(Focus, blend);
        _shownView = _shownView.Lerp(View, blend);
        Place();
    }

    private void Place()
    {
        var direction = Basis.FromEuler(new Vector3(-_shownView.Y, _shownView.X, 0)).Z;
        var eye = _shownFocus + (direction * Mathf.Exp(_shownView.Z));
        eye.Y = Mathf.Max(eye.Y, land.SurfaceAt(eye.X, eye.Z) + EyeHeight);
        _camera.Position = eye;
        _camera.LookAt(_shownFocus);
    }
}
