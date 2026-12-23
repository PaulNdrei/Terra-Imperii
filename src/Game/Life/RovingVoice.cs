using Godot;
using Terra.Game.Audio;

namespace Terra.Game.Life;

/// <summary>A sound that lasts, for one kind of place. It never jumps to another place: it gets quiet, moves, and comes back.</summary>
/// <param name="sound">The sound, which is a loop.</param>
/// <param name="height">The height of the sound at a place.</param>
internal sealed partial class RovingVoice(Sound sound, Func<Vector2, float> height) : Node3D
{
    private const float FadeSpeed = 0.7f;
    private AudioStreamPlayer3D? _player;
    private float _loud;

    public RovingVoice()
        : this(null!, null!)
    {
    }

    /// <summary>The place that must sound, or null for silence.</summary>
    public Vector2? Goal { get; set; }

    public override void _Ready() => _player = Sounds.Attach(sound, this);

    /// <param name="strength">The loudness at the place, from 0 to 1.</param>
    /// <param name="step">The seconds since the last picture.</param>
    public void Move(float strength, float step)
    {
        if (_player is not { } player)
        {
            return;
        }
        if (Goal is { } goal && _loud < 0.02f)
        {
            Position = new(goal.X, height(goal), goal.Y);
        }
        var isThere = Goal is { } end && Surroundings.Flat(Position).DistanceTo(end) < 1;
        _loud = Mathf.MoveToward(_loud, isThere ? strength : 0, step * FadeSpeed);
        Sounds.Turn(player, _loud);
    }
}
