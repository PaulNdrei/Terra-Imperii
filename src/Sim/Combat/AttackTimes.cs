namespace Terra.Sim.Combat;

/// <summary>
/// Each way to attack. The names are those of the animations in `people.glb`. Only the sling has no animation yet.
/// </summary>
public enum Attack : byte
{
    CutRight,
    CutLeft,
    CutDown,
    Thrust,
    CutRightSpear,
    CutLeftSpear,
    CutDownSpear,
    ThrustSpear,
    DrawBow,
    Sling,
}

/// <summary>
/// The three times of an attack, in milliseconds. A tick of the rules has 100, so the rules must add up the milliseconds
/// and not round each time to ticks. The animations of `art/people` have the same times, and a test compares them, so
/// change both together.
/// </summary>
/// <param name="WindUp">The other person sees the attack come, and has this time to answer.</param>
/// <param name="Hit">The weapon can meet a person in this time. For a bow, the arrow leaves.</param>
/// <param name="Recover">The attacker cannot do another thing yet.</param>
public readonly record struct AttackTimes(int WindUp, int Hit, int Recover)
{
    /// <summary>
    /// A dodge covers this way over the ground at an even speed. The animation is for a person of 1.70 m. The rules
    /// know no height, so all people go this far. The screen must stretch the step, or the feet of others slide.
    /// </summary>
    public const int DodgeMillimetres = 1200;

    public const int DodgeMilliseconds = 600;

    /// <summary>A shield is up after this time. The animation needs a little more, but its end changes nothing.</summary>
    public const int RaiseMilliseconds = 200;

    public int Total => WindUp + Hit + Recover;

    public static AttackTimes Of(Attack attack) => attack switch
    {
        Attack.CutRight or Attack.CutLeft or Attack.CutDown or Attack.Thrust => new(500, 150, 500),
        Attack.CutRightSpear or Attack.CutLeftSpear or Attack.CutDownSpear or Attack.ThrustSpear => new(600, 150, 600),
        Attack.DrawBow => new(1400, 100, 600),
        Attack.Sling => new(1000, 100, 700),
        _ => throw new ArgumentOutOfRangeException(nameof(attack), attack, "This attack has no times."),
    };
}
