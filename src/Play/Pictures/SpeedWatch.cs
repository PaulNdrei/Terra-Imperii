namespace Terra.Play.Pictures;

/// <summary>
/// Looks at the speed while the player plays, and finds a computer that is too slow for the quality. So a weak computer
/// gets a fluid game with no visit to the settings.
/// </summary>
public sealed class SpeedWatch
{
    private const double Goal = 30;

    // With the limit of 30, a good computer is always a little under it.
    private const double GoalWithLimit = 27;
    private const double PartSeconds = 8;
    private const int SlowParts = 2;

    // A longer stop is the loading of a city or a computer that slept, and not the speed of the picture.
    private const double LongestFrame = 0.5;

    private double _seconds;
    private int _frames;
    private int _slow;

    /// <summary>Adds the seconds of one frame. It returns the quality to change to, or null.</summary>
    public Quality? Add(double seconds, PictureChoice choice)
    {
        if (choice.IsChosen || choice.Quality == Quality.Low || seconds > LongestFrame)
        {
            Forget();
            return null;
        }
        _seconds += seconds;
        _frames++;
        if (_seconds < PartSeconds)
        {
            return null;
        }
        var isSlow = _frames / _seconds < (choice.Limit == 30 ? GoalWithLimit : Goal);
        (_seconds, _frames, _slow) = (0, 0, isSlow ? _slow + 1 : 0);
        if (_slow < SlowParts)
        {
            return null;
        }
        Forget();
        return choice.Quality + 1;
    }

    /// <summary>Begins again, because the next frames have nothing to do with the last ones.</summary>
    public void Forget() => (_seconds, _frames, _slow) = (0, 0, 0);
}
