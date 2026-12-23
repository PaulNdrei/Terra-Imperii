using Godot;
using Terra.Sim.Combat;

namespace Terra.Game.People;

/// <summary>One part of a drill: a movement, its seconds, and the metres to the left and to the front.</summary>
internal readonly record struct Exercise(Move Move, float Seconds, float Left = 0, float Front = 0);

/// <summary>Movements of combat in an order that has no rules, only for pictures. A drill ends where it began.</summary>
internal sealed class Drill
{
    private const float Step = 1.16f; // two steps of the clip
    private const float StepSeconds = 1.8f;
    private const float Dodge = AttackTimes.DodgeMillimetres / 1000f;
    private const float DodgeSeconds = AttackTimes.DodgeMilliseconds / 1000f;
    private static readonly Exercise Wait = new(Move.Ready, 0.9f);

    private readonly Exercise[] _exercises;
    private readonly float _seconds;

    private Drill(params Exercise[] exercises) => (_exercises, _seconds) = (exercises, exercises.Sum(exercise => exercise.Seconds));

    /// <summary>The movements that have a drill.</summary>
    public static IEnumerable<Move> Moves => Enum.GetValues<Move>().Where(move => move is >= Move.Ready and <= Move.Salute);

    public static bool IsForBow(Move move) => move is Move.DrawBow or Move.AimBow or Move.ReleaseBow;

    /// <summary>These need a shield or a blade.</summary>
    public static bool IsForHand(Move move) => move is >= Move.CutRight and <= Move.ShieldHit;

    /// <summary>The drill that shows a movement, with what comes before and after it.</summary>
    public static Drill Of(Move move, bool hasSpear) => move switch
    {
        Move.StepFront or Move.StepBack => new(new(Move.StepFront, StepSeconds, 0, Step), Wait, new(Move.StepBack, StepSeconds, 0, -Step), Wait),
        Move.StepLeft or Move.StepRight => new(new(Move.StepLeft, StepSeconds, Step), Wait, new(Move.StepRight, StepSeconds, -Step), Wait),
        Move.DodgeFront or Move.DodgeBack => new(Wait, new(Move.DodgeBack, DodgeSeconds, 0, -Dodge), Wait, new(Move.DodgeFront, DodgeSeconds, 0, Dodge)),
        Move.DodgeLeft or Move.DodgeRight => new(Wait, new(Move.DodgeLeft, DodgeSeconds, Dodge), Wait, new(Move.DodgeRight, DodgeSeconds, -Dodge)),
        Move.CutRight or Move.CutLeft or Move.CutDown or Move.Thrust => new(Wait, new(move, SecondsOf(move, hasSpear))),
        Move.Blocked => new(Wait, new(move, 0.7f)),
        Move.RaiseShield or Move.HoldShield or Move.LowerShield or Move.ShieldHit =>
            new(Wait, new(Move.RaiseShield, 0.3f), new(Move.HoldShield, 0.7f), new(Move.ShieldHit, 0.5f), new(Move.HoldShield, 0.7f), new(Move.LowerShield, 0.4f)),
        Move.LightWound => new(Wait, new(move, 0.6f)),
        Move.HeavyWound => new(Wait, new(move, 1.3f)),
        Move.Fall or Move.Lie or Move.GetUp => new(Wait, new(Move.Fall, 1.3f), new(Move.Lie, 2.0f), new(Move.GetUp, 1.9f)),
        Move.DrawBow or Move.AimBow or Move.ReleaseBow => new(Wait, new(Move.DrawBow, 1.4f), new(Move.AimBow, 1.0f), new(Move.ReleaseBow, 0.7f)),
        Move.Salute => new(Wait, new(move, 1.8f)),
        _ => new(Wait),
    };

    private static float SecondsOf(Move move, bool hasSpear) =>
        AttackTimes.Of(Enum.Parse<Attack>(move + (hasSpear ? "Spear" : string.Empty))).Total / 1000f;

    /// <summary>What the person does after some seconds, how far that is, and the way from the start of the drill.</summary>
    public (Move Move, float? Progress, Vector2 Way) At(float seconds)
    {
        var left = seconds % _seconds;
        var way = Vector2.Zero;
        foreach (var exercise in _exercises)
        {
            var share = Math.Clamp(left / exercise.Seconds, 0, 1);
            if (left < exercise.Seconds)
            {
                var repeats = exercise.Move is Move.Ready or Move.HoldShield or Move.Lie or Move.AimBow or (>= Move.StepFront and <= Move.StepRight);
                return (exercise.Move, repeats ? null : share, way + (new Vector2(exercise.Left, exercise.Front) * share));
            }
            way += new Vector2(exercise.Left, exercise.Front);
            left -= exercise.Seconds;
        }
        return (Move.Ready, null, Vector2.Zero);
    }
}
