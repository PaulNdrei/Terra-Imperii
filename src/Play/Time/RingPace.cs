namespace Terra.Play.Time;

/// <summary>
/// Keeps the rings of light rare, so a ring still means something in a large city where a house or a road is ready all
/// the time. The first one is large. Those that come soon after it are small and quiet.
/// </summary>
public sealed class RingPace
{
    /// <summary>The seconds from one large ring to the next one.</summary>
    public const double Quiet = 20;

    /// <summary>The size and the light of a small ring, as a share of a large one.</summary>
    public const float Small = 0.4f;

    private double _last = double.NegativeInfinity;

    /// <summary>The share of the next ring: 1, or <see cref="Small"/>.</summary>
    /// <param name="now">Seconds on the screen, not of the game: at a high speed the rings must not come faster.</param>
    public float Next(double now)
    {
        if (now - _last < Quiet)
        {
            return Small;
        }
        _last = now;
        return 1;
    }
}
