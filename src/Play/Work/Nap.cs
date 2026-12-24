using Terra.Sim.Actions;

namespace Terra.Play.Work;

/// <summary>
/// The sleep of one person, as the picture shows it. In the rules, a night is many short sleeps with one empty tick between
/// them. Without this, the person gets up and lies down again each time.
/// </summary>
public sealed class Nap
{
    // A person who really gets up starts to walk, or begins another action.
    private const int EmptyTicks = 3;

    private Doing? _sleep;
    private long _at;

    /// <summary>What the person does now: the last sleep goes on through an empty moment.</summary>
    /// <param name="doing">What the rules say, or null when the person has no action.</param>
    /// <param name="now">The tick of the rules.</param>
    /// <param name="walks">The person moves, so the sleep is over.</param>
    public Doing? Follow(Doing? doing, long now, bool walks)
    {
        if (doing is { Act.Deed: Deed.Sleep })
        {
            (_sleep, _at) = (doing, now);
        }
        else if (doing is not null || walks || now - _at > EmptyTicks)
        {
            _sleep = null;
        }
        return doing ?? _sleep;
    }
}
