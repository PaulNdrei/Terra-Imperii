namespace Terra.Play.Life;

/// <summary>How long an animal tries to come to its goal. Trunks can close each way, and then it must want something else.</summary>
public sealed class Patience
{
    private const float Seconds = 4;

    private float _nearest = float.MaxValue;
    private float _waited;

    /// <summary>Follows the walk. It is true when the goal came no nearer for some seconds, and then it starts again.</summary>
    /// <param name="far">The distance to the goal now.</param>
    /// <param name="seconds">The time since the last call.</param>
    public bool Ends(float far, float seconds)
    {
        (_nearest, _waited) = far < _nearest - 0.02f ? (far, 0) : (_nearest, _waited + seconds);
        if (_waited < Seconds)
        {
            return false;
        }
        Forget();
        return true;
    }

    /// <summary>A new goal: the old distance says nothing about it.</summary>
    public void Forget() => (_nearest, _waited) = (float.MaxValue, 0);
}
