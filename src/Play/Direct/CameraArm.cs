using System.Numerics;

namespace Terra.Play.Direct;

/// <summary>
/// How far the camera is behind a body that the player leads. The camera is always on a free line from the eyes, so it is
/// never in a wall. It also looks to both sides of this line. A wall there pulls it a little, and more and more until the
/// wall is behind the body. So the distance changes with the turn of the player, and it never jumps.
/// </summary>
public sealed class CameraArm
{
    // The camera may be this much farther for each radian between its line and a wall. More would be a faster move.
    private const float Slope = 3;

    // The camera is already near enough this many radians before the wall is behind the body.
    private const float Early = 0.09f;
    private const float RadiansBetween = 0.09f;
    private const int Beside = 10;

    // In parts of the way for each second. The way back is slow, so that a post does not make the camera swing.
    private const float Nearer = 30;
    private const float Farther = 4;
    private const float ToTheSide = 6;
    private const float ToTheEyes = 9;
    private const float FastestAway = 4; // metres in a second
    private const float FastestNear = 9;
    private const float SlowTurn = 1; // radians in a second

    // A body that is nearer than this fades, and it is gone before the camera is in its hair.
    private const float Whole = 1.15f;
    private const float Gone = 0.6f;

    // Up and down a wall is rare, so a few lines are enough there. The nearest directions come first.
    private static readonly (float Turn, float Rise, float Angle)[] Around =
    [
        .. from rise in (float[])[0, 0.15f, -0.15f, 0.35f, -0.35f]
           from side in Enumerable.Range(-Beside, (Beside * 2) + 1)
           let turn = side * RadiansBetween
           let angle = MathF.Sqrt((turn * turn) + (rise * rise))
           where angle > 0
           orderby angle
           select (turn, rise, angle),
    ];

    // From straight aside to almost behind.
    private static readonly float[] Asides = [0, 0.3f, 0.6f, 0.9f];

    private bool _isNew = true;
    private float _aside;
    private Vector3 _back = Vector3.UnitZ;

    /// <summary>From the eyes to the camera, in metres.</summary>
    public float Distance { get; private set; }

    /// <summary>The direction from the eyes to the camera, 1 long.</summary>
    public Vector3 Way { get; private set; } = Vector3.UnitZ;

    /// <summary>How much of a body shows when the camera is this far from its head, from 0 to 1.</summary>
    public static float Shown(float distance)
    {
        var share = Math.Clamp((distance - Gone) / (Whole - Gone), 0, 1);
        return share * share * (3 - (2 * share));
    }

    /// <summary>The next picture begins at the right place, with no way to it.</summary>
    public void Restart() => _isNew = true;

    /// <summary>Finds the place of the camera for one picture.</summary>
    /// <param name="right">The right side of the camera, 1 long.</param>
    /// <param name="back">The direction from the front of the camera to its back, 1 long.</param>
    /// <param name="aside">How far to the right the camera wants to be, in metres.</param>
    /// <param name="behind">How far behind the eyes it wants to be, in metres. With 0 it goes to the eyes.</param>
    /// <param name="free">How far the camera can go from the eyes in a direction, at most the given metres.</param>
    /// <param name="seconds">The time of the picture.</param>
    public void Follow(Vector3 right, Vector3 back, float aside, float behind, Func<Vector3, float, float> free, float seconds)
    {
        float Part(float speed) => _isNew ? 1 : 1 - MathF.Exp(-speed * seconds);
        if (behind <= 0)
        {
            Distance = float.Lerp(Distance, 0, Part(ToTheEyes));
            _isNew = false;
            return;
        }

        // Beside a wall, the camera goes behind the body. This keeps the distance.
        var room = aside;
        foreach (var turn in aside > 0 ? Asides : [])
        {
            var (sin, cos) = MathF.SinCos(turn);
            room = MathF.Min(room, free((right * cos) + (back * sin), aside / cos) * cos);
        }
        _aside = float.Lerp(_aside, room, Part(ToTheSide));
        var arm = (right * _aside) + (back * behind);
        var whole = arm.Length();
        // Only the player turns. The camera can go to the side on its own beside a rock.
        var isTurning = _isNew || MathF.Acos(Math.Clamp(Vector3.Dot(_back, back), -1, 1)) > SlowTurn * seconds;
        (Way, _back) = (arm / whole, back);

        var straight = free(Way, whole);
        var wish = straight;
        var up = Vector3.Cross(back, right);
        foreach (var (turn, rise, angle) in Around)
        {
            // The directions after this one are farther from the line, so they cannot pull more.
            var more = MathF.Max(0, angle - Early) * Slope;
            if (more >= wish)
            {
                break;
            }
            var way = Vector3.Transform(Way, Quaternion.CreateFromAxisAngle(right, rise) * Quaternion.CreateFromAxisAngle(up, turn));
            wish = MathF.Min(wish, free(way, whole) + more);
        }
        var before = Distance;
        var step = (wish - Distance) * Part(wish < Distance ? Nearer : Farther);
        Distance += _isNew ? step : Math.Clamp(step, -FastestNear * seconds, FastestAway * seconds);

        // Never in a wall, also after a very fast turn. Only a body that comes out of a thing, such as a boulder that the
        // rules do not know, has a wall behind it at once. Then the camera glides through it, because a jump is worse.
        Distance = MathF.Min(Distance, isTurning ? straight : MathF.Max(straight, before - (FastestNear * seconds)));
        _isNew = false;
    }
}
