namespace Terra.Play.Falls;

/// <summary>
/// How a tree falls, from the last blow. The trunk cracks and leans, then its own weight pulls it down, faster and faster.
/// The crown is a spring: it gives way on the ground, and the trunk comes to rest. The sound of the fall has the same
/// moments, see `falling_tree` in `art/music/synth/work.py`.
/// </summary>
public sealed class TreeFall
{
    /// <summary>The last wood breaks, in seconds.</summary>
    public const float Breaks = 2.3f;

    /// <summary>The crown meets the ground.</summary>
    public const float Lands = 3.65f;

    /// <summary>People cut the branches. First the leaves go away, then the limbs, and the trunk sinks to the ground.</summary>
    public const float BranchesGo = 4.8f;

    /// <summary>Only the trunk is left, and its cuts open.</summary>
    public const float Bare = 6.2f;

    /// <summary>The first log rolls away from the trunk.</summary>
    public const float Rolls = 6.9f;

    /// <summary>The last log is in its place in the pile. The rules make the pile at this moment, at the same place.</summary>
    public const float LogsLie = 9.5f;

    /// <summary>Nothing is left to show. The pile was already there for a moment, so nothing blinks.</summary>
    public const float Ends = LogsLie + 0.1f;

    /// <summary>The time that one log needs for its short way.</summary>
    public const float RollTime = 1.2f;

    private const int Steps = 120;
    private const float Lean = 0.075f;

    // The crown: hard, and with much friction, so the trunk moves up once and a little.
    private const float Hard = 190;
    private const float Friction = 9;

    private readonly float[] _angles = new float[(int)(LogsLie * Steps) + 1];

    /// <param name="rest">The angle from upright where the crown meets the ground, in radians.</param>
    public TreeFall(float rest)
    {
        // The weight that brings this tree to this ground in the time of the sound.
        var (low, high) = (0.1f, 60f);
        for (var i = 0; i < 24; i++)
        {
            var middle = (low + high) / 2;
            (low, high) = Drop(middle, rest) > Lands ? (middle, high) : (low, middle);
        }
        Drop(high, rest);
    }

    /// <summary>The angle of the trunk from upright, in radians.</summary>
    public float At(float seconds)
    {
        var at = Math.Clamp(seconds * Steps, 0, _angles.Length - 1);
        var first = Math.Min((int)at, _angles.Length - 2);
        return _angles[first] + ((_angles[first + 1] - _angles[first]) * (at - first));
    }

    /// <summary>How far a log is on its way to the pile, from 0 to 1 and with the same speed all the time.</summary>
    /// <param name="log">The number of the log, in the order in which they go.</param>
    /// <param name="logs">The number of logs of the tree.</param>
    /// <param name="seconds">The time after the last blow.</param>
    public static float Way(int log, int logs, float seconds)
    {
        // The last one lies still just before the rules bring the pile.
        var first = Rolls + (log * (LogsLie - 0.15f - RollTime - Rolls) / Math.Max(1, logs - 1));
        return Math.Clamp((seconds - first) / RollTime, 0, 1);
    }

    // Fills the angles, and gives the moment when the crown meets the ground.
    private float Drop(float weight, float rest)
    {
        var (angle, speed, landed) = (0f, 0f, float.MaxValue);
        for (var i = 0; i < _angles.Length; i++)
        {
            var now = i / (float)Steps;
            if (now < Breaks)
            {
                // The wood gives way in small steps, and each one shakes the crown.
                var part = now / Breaks;
                (angle, speed) = (Lean * part * part * part, 3 * Lean * part * part / Breaks);
                _angles[i] = angle + (0.0035f * part * MathF.Sin(now * 31) * MathF.Sin(now * 7));
                continue;
            }
            var pull = weight * MathF.Sin(angle);
            if (angle > rest)
            {
                landed = Math.Min(landed, now);
                pull = (Hard * (rest - angle)) - (Friction * speed);
            }
            speed += pull / Steps;
            angle += speed / Steps;
            _angles[i] = angle;
        }
        return landed;
    }
}
