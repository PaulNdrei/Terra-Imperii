namespace Terra.Play.Details;

/// <summary>A single thing that shows only when the camera is near. It comes and goes softly.</summary>
public sealed class Appearance(float limit)
{
    private bool _isFirst = true;
    private bool _isNear;

    /// <summary>The part of the thing that shows, from 0 to 1.</summary>
    public float Shown { get; private set; }

    /// <summary>Looks from a distance, and moves on by some seconds. It returns the part that shows.</summary>
    public float Follow(float distance, float seconds)
    {
        _isNear = distance < limit * (1 + (_isFirst ? 0 : _isNear ? DetailGroup.Margin : -DetailGroup.Margin));
        var goal = _isNear ? 1f : 0f;
        var step = _isFirst ? 1 : seconds / DetailGroup.Seconds;
        _isFirst = false;
        return Shown = goal > Shown ? Math.Min(goal, Shown + step) : Math.Max(goal, Shown - step);
    }
}
