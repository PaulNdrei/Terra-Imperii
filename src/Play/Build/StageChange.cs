namespace Terra.Play.Build;

/// <summary>
/// How a building goes from one stage of its work to another one on the screen. First the new part rises from the
/// ground, while the old one stays. Then the old one goes away from its top. A demolition does both at the same time,
/// because the people see the walls go down. At the end, all that is left goes away together.
/// </summary>
public sealed class StageChange
{
    /// <summary>The number of no stage: the ground is empty.</summary>
    public const int None = -1;

    private const float RiseSeconds = 2.4f;
    private const float LeaveSeconds = 1.4f;

    private int _wanted = None;
    private bool _isFirst = true;

    /// <summary>The stage that comes or stands.</summary>
    public int Now { get; private set; } = None;

    /// <summary>The stage that goes away, or <see cref="None"/>.</summary>
    public int Before { get; private set; } = None;

    /// <summary>How much of <see cref="Now"/> stands, from 0 to 1.</summary>
    public float Risen { get; private set; } = 1;

    /// <summary>How much of <see cref="Before"/> still stands, from 1 to 0.</summary>
    public float Left { get; private set; }

    public bool IsDone => Before == None && Risen >= 1 && _wanted == Now;

    /// <summary>The rules say a stage. The first one shows at once: it was there when the game began.</summary>
    public void Go(int stage)
    {
        _wanted = stage;
        if (_isFirst)
        {
            (_isFirst, Now) = (false, stage);
        }
        Begin();
    }

    /// <summary>Moves on by some seconds.</summary>
    public void Follow(float seconds)
    {
        var isEnd = _wanted == None;
        var isRising = !isEnd && Risen < 1;
        if (Before != None && (!isRising || Now < Before))
        {
            Left = Math.Max(0, Left - (seconds / LeaveSeconds));
            Before = Left > 0 ? Before : None;
        }
        if (isEnd && Now != None)
        {
            Risen = Math.Max(0, Risen - (seconds / LeaveSeconds));
            (Now, Risen) = Risen > 0 ? (Now, Risen) : (None, 1);
        }
        else if (isRising)
        {
            Risen = Math.Min(1, Risen + (seconds / (Now < Before ? LeaveSeconds : RiseSeconds)));
        }
        Begin();
    }

    // Only one change at a time. A fast game can leave out a stage between two others.
    private void Begin()
    {
        if (_wanted == Now || _wanted == None || Before != None || Risen < 1)
        {
            return;
        }
        (Before, Now, Left, Risen) = (Now, _wanted, 1, 0);
    }
}
