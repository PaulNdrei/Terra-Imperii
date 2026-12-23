namespace Terra.Play.Hearing;

/// <summary>A motion that repeats, in an action that ends. Only whole turns fit, so each action shows and sounds the same.</summary>
public static class WholeTurns
{
    // An action never starts or ends at the strongest moment of a turn. The picture could miss it there.
    private const double Start = 0.3;
    private const double Spread = 0.2;

    /// <summary>How many turns are done.</summary>
    /// <param name="done">The time since the start of the action.</param>
    /// <param name="action">The length of the action.</param>
    /// <param name="turn">The length of one turn at its own speed.</param>
    /// <param name="offset">From 0 to 1. It is different for each person, so they do not move as one.</param>
    public static double At(double done, double action, double turn, double offset) =>
        Start + (Spread * offset) + (Math.Clamp(done / Math.Max(1, action), 0, 1) * Math.Max(1, Math.Round(action / turn)));
}
