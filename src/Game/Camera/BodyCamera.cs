using Godot;

namespace Terra.Game.Camera;

/// <summary>
/// The camera at a body that the player leads: behind the shoulder, or at the eyes. It flies from the camera of the
/// city to the body, and back.
/// </summary>
public sealed partial class BodyCamera(StrategyCamera city, Func<Vector3, Vector3, bool> isFree) : Node3D
{
    private const float FlightSeconds = 1.1f;
    /// <summary>The turn for one pixel of the mouse.</summary>
    public const float Sensitivity = 0.0024f;
    private const float Lowest = -1.2f;
    private const float Highest = 1.1f;
    private const float Shoulder = 0.6f;
    private const float Behind = 3.1f;

    // In a house, the camera looks over the walls, because the roof is open.
    private const float BehindInside = 5.5f;
    private const float LeastTiltInside = 1.02f;
    private const float Step = 0.12f;
    private const float Soft = 9;
    private const float FaceSoft = 4;

    // During the work, the camera goes to the side, so that the body does not hide its own hands.
    private const float WorkShoulder = 1.5f;
    private const float WorkTurn = 0.5f;
    private const float WorkBehind = 2.5f;
    private const float KickSeconds = 0.22f;
    private const float KickTurn = 0.011f;

    private readonly Camera3D _camera = new() { Fov = 62, Near = 0.06f, Far = 9000 };
    private float _turn;
    private float _tilt;
    private float _shownTilt;
    private float _distance = Behind;
    private float _aside = Shoulder;
    private float _flight;
    private float _work;
    private float _kick;
    private bool _isLeaving;
    private float? _goal;
    private float _goalTilt;
    private Transform3D _from = Transform3D.Identity;
    private float _fromFov;

    public BodyCamera()
        : this(null!, (_, _) => true)
    {
    }

    /// <summary>At the eyes of the body.</summary>
    public bool IsFirstPerson { get; set; }

    /// <summary>The camera is at the eyes now, so the head of the body would be in the way.</summary>
    public bool IsAtEyes => IsFirstPerson && _distance < 0.5f && !_isLeaving && _flight > 0.8f;

    public bool IsActive => _camera.Current;

    /// <summary>The turn around the vertical axis. At 0, the camera looks to the north.</summary>
    public float Turn => _turn;

    /// <summary>The direction on the ground to the front of the camera. Y is south.</summary>
    public Vector2 Front => new(-Mathf.Sin(_turn), -Mathf.Cos(_turn));

    public override void _Ready() => AddChild(_camera);

    /// <summary>Leaves the camera of the city and flies to the body.</summary>
    public void Enter()
    {
        (_from, _fromFov) = _camera.Current ? (_camera.GlobalTransform, _camera.Fov) : (city.Eye.GlobalTransform, city.Eye.Fov);
        (_turn, _tilt, _shownTilt) = (city.Pose.X, 0.22f, 0.22f);
        (_flight, _isLeaving, _work, _distance, _goal) = (0, false, 0, IsFirstPerson ? 0 : Behind, null);
        _camera.GlobalTransform = _from;
        _camera.MakeCurrent();
    }

    /// <summary>Flies back to the camera of the city.</summary>
    public void Leave()
    {
        (_from, _fromFov) = (_camera.GlobalTransform, _camera.Fov);
        (_flight, _isLeaving) = (0, true);
    }

    /// <summary>Turns softly to a direction on the ground, until the player moves the mouse. Y is south.</summary>
    /// <param name="way">The direction.</param>
    /// <param name="tilt">How far down to look, in radians, or null for no change.</param>
    public void Face(Vector2 way, float? tilt = null) => (_goal, _goalTilt) = (Mathf.Atan2(-way.X, -way.Y), tilt ?? _tilt);

    /// <summary>A small push of the head, for a blow of the own tool.</summary>
    public void Kick() => _kick = 1;

    /// <summary>Turns with the mouse, in pixels.</summary>
    public void Look(Vector2 pixels)
    {
        _goal = pixels == Vector2.Zero ? _goal : null;
        _turn = Mathf.Wrap(_turn - (pixels.X * Sensitivity), -Mathf.Pi, Mathf.Pi);
        _tilt = Mathf.Clamp(_tilt + (pixels.Y * Sensitivity), Lowest, Highest);
    }

    /// <summary>Follows the body for one picture.</summary>
    /// <param name="feet">The place of the body.</param>
    /// <param name="tall">The height of the body.</param>
    /// <param name="isInside">The body is in a house.</param>
    /// <param name="isWorking">The hands are at work.</param>
    /// <param name="seconds">The time of the picture.</param>
    public void Follow(Vector3 feet, float tall, bool isInside, bool isWorking, float seconds)
    {
        if (!_camera.Current)
        {
            return;
        }
        _flight = Mathf.Min(1, _flight + (seconds / FlightSeconds));
        var share = Mathf.SmoothStep(0, 1, _flight);
        if (_isLeaving)
        {
            Blend(city.Eye.GlobalTransform, city.Eye.Fov, share);
            if (_flight >= 1)
            {
                city.Eye.MakeCurrent();
            }
            return;
        }
        var blend = 1 - Mathf.Exp(-Soft * seconds);
        if (_goal is { } goal)
        {
            _turn = Mathf.Wrap(Mathf.LerpAngle(_turn, goal, 1 - Mathf.Exp(-FaceSoft * seconds)), -Mathf.Pi, Mathf.Pi);
            _tilt = Mathf.Lerp(_tilt, _goalTilt, 1 - Mathf.Exp(-FaceSoft * seconds));
            _goal = Mathf.Abs(Mathf.AngleDifference(_turn, goal)) < 0.01f && Mathf.Abs(_tilt - _goalTilt) < 0.01f ? null : goal;
        }
        var isOver = isInside && !IsFirstPerson;
        _shownTilt = Mathf.Lerp(_shownTilt, isOver ? Mathf.Max(_tilt, LeastTiltInside) : _tilt, 1 - Mathf.Exp(-22 * seconds));
        _work = Mathf.Lerp(_work, isWorking && !isOver && !IsFirstPerson ? 1 : 0, 1 - Mathf.Exp(-3.5f * seconds));
        _kick = Mathf.Max(0, _kick - (seconds / KickSeconds));
        var basis = Basis.FromEuler(new(-_shownTilt - (_kick * _kick * KickTurn), _turn + (_work * WorkTurn), 0));
        var eyes = feet + (Vector3.Up * tall * 0.93f);

        // Beside the body there can be a wall too.
        var aside = isOver ? 0 : Mathf.Lerp(Shoulder, WorkShoulder, _work);
        _aside = Mathf.Lerp(_aside, isOver || IsFirstPerson ? aside : Free(eyes, eyes, basis.X, aside), blend);
        var pivot = eyes + (basis.X * _aside * Mathf.Min(1, _distance));
        var wish = IsFirstPerson ? 0 : isOver ? BehindInside : Mathf.Lerp(Behind, WorkBehind, _work);

        // From the whole shoulder, not from the pivot: that one moves with the distance, and the camera would swing.
        var free = isOver ? wish : Free(eyes, eyes + (basis.X * _aside), basis.Z, wish);

        // A wall pulls the camera near at once. The way back is slow, so that a post does not make it jump.
        _distance = free < _distance && !IsFirstPerson && !isOver ? Mathf.Lerp(_distance, free, 1 - Mathf.Exp(-30 * seconds)) : Mathf.Lerp(_distance, free, blend);
        Blend(new(basis, pivot + (basis.Z * _distance)), 62, share);
    }

    private void Blend(Transform3D to, float fov, float share)
    {
        _camera.GlobalTransform = share >= 1 ? to : new(
            new Basis(_from.Basis.GetRotationQuaternion().Slerp(to.Basis.GetRotationQuaternion(), share)),
            _from.Origin.Lerp(to.Origin, share));
        _camera.Fov = Mathf.Lerp(_fromFov, fov, share);
    }

    private float Free(Vector3 eyes, Vector3 pivot, Vector3 back, float wish)
    {
        for (var far = 0f; far < wish; far += Step)
        {
            if (!isFree(eyes, pivot + (back * (far + Step))))
            {
                return far;
            }
        }
        return wish;
    }
}
