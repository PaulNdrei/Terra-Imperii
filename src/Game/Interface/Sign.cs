namespace Terra.Game.Interface;

internal enum Sign
{
    None,
    Pause,
    Slow,
    Middle,
    Fast,
    Person,
    Free,
    Idle,
    Build,
    Close,
    GiveWork,
    LeaveJob,
    PutDown,
    ShowWorkers,
    BuildAnother,
    CancelSite,
    Replace,
    Demolish,
    KeepBuilding,
    ChangeEffort,
    Center,
    TakeControl,
    Remember,
    Warning,
    Done,

    /// <summary>A danger. Its shape differs from a warning too, for a player who does not see the red.</summary>
    Danger,
    News,
    Food,
    Water,
    Sleep,
    Warmth,
    Bed,
    Happy,
    Calm,
    Sad,
    Up,
    Down,

    /// <summary>The flag on the houses of another city.</summary>
    Pennant,
    Trust,
    Fear,
    Trade,
    Grievances,

    /// <summary>A line that goes up and down.</summary>
    Chart,
    Left,
    Right,
    More,
    Less,

    /// <summary>What a land has: grain, a tree and rock. The river is the sign of the water.</summary>
    Fields,
    Woods,
    Rock,
    // Of a fight.
    Attack,
    Hold,

    /// <summary>Three lines of wind.</summary>
    Breath,

    /// <summary>A star for the next wish.</summary>
    Wish,
}
