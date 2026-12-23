namespace Terra.Play.Details;

/// <summary>
/// The level of detail of a thing that moves by itself, such as a person. During a change it has two levels. A level
/// below zero is out of sight.
/// </summary>
public sealed class LevelChange
{
    public int Now { get; private set; } = -1;

    /// <summary>The level that goes away, or -1 when nothing changes.</summary>
    public int Before { get; private set; } = -1;

    /// <summary>The part of the change that is done, from 0 to 1.</summary>
    public float Part { get; private set; }

    public void Follow(int level, float seconds)
    {
        if (level < 0 || Now < 0)
        {
            (Now, Before, Part) = (level, -1, 0);
            return;
        }
        if (Before >= 0)
        {
            Part += seconds / DetailGroup.Seconds;
            if (Part >= 1)
            {
                (Before, Part) = (-1, 0);
            }
            return;
        }
        if (level != Now)
        {
            (Now, Before, Part) = (level, Now, 0);
        }
    }
}
