namespace Terra.Play.Pictures;

/// <summary>
/// Looks at the speed while the player plays, and finds a computer that is too slow for the quality. So a weak computer
/// gets a fluid game with no visit to the settings.
/// </summary>
public sealed class SpeedWatch
{
    // The target is 30. A screen of 30 Hz and a limit of 30 give a little less than that, and they are not slow.
    private const double Goal = 27;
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
        if (choice.IsChosen || choice.Shown == Quality.Low || seconds > LongestFrame)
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
        var isSlow = _frames / _seconds < Goal;
        (_seconds, _frames, _slow) = (0, 0, isSlow ? _slow + 1 : 0);
        if (_slow < SlowParts)
        {
            return null;
        }
        Forget();
        return choice.Shown + 1;
    }

    /// <summary>Begins again, because the next frames have nothing to do with the last ones.</summary>
    public void Forget() => (_seconds, _frames, _slow) = (0, 0, 0);
}
