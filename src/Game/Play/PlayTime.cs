using Terra.Play.Time;

namespace Terra.Game.Play;

/// <summary>The speed of the time, for the keys and the buttons.</summary>
internal sealed partial class PlayState
{
    public void TogglePause()
    {
        if (OwnsTime())
        {
            clock.IsPaused = !clock.IsPaused;
        }
    }

    public void SetSpeed(int speed)
    {
        if (OwnsTime())
        {
            (clock.Speed, clock.IsPaused) = (speed, false);
        }
    }

    // In a shared city, the time belongs to everybody.
    private bool OwnsTime()
    {
        if (clock.IsShared)
        {
            Say(texts["together.no-pause"]);
        }
        return !clock.IsShared;
    }

    /// <summary>One speed up or down. Down from the slowest speed is a pause.</summary>
    public void ChangeSpeed(int step)
    {
        if (!OwnsTime())
        {
            return;
        }
        var at = clock.IsPaused ? -1 : GameClock.Speeds.ToList().IndexOf(clock.Speed);
        var next = Math.Clamp(at + step, -1, GameClock.Speeds.Count - 1);
        if (next < 0)
        {
            clock.IsPaused = true;
            return;
        }
        SetSpeed(GameClock.Speeds[next]);
    }
}
