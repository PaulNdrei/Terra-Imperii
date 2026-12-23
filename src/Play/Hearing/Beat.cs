namespace Terra.Play.Hearing;

/// <summary>When a sound begins in a motion that repeats, so that the ear and the eye agree.</summary>
/// <param name="At">The moment in the motion, from 0 to 1. A tool hits at 0.</param>
/// <param name="Lead">The seconds from the start of the sound to its strongest moment.</param>
/// <param name="Times">How often it comes in one motion, at equal distances.</param>
public readonly record struct Beat(float At = 0, float Lead = 0, int Times = 1)
{
    /// <summary>The motion goes over the moment between two pictures. Both numbers count motions.</summary>
    /// <param name="before">How many motions were done at the picture before.</param>
    /// <param name="now">How many motions are done now.</param>
    /// <param name="seconds">The length of one motion at normal speed.</param>
    /// <param name="speed">The speed of the game. A sound is never faster, so it must begin earlier.</param>
    public bool Falls(double before, double now, double seconds = 1, int speed = 1)
    {
        var start = At - (Lead * speed / seconds);
        return now > before && Math.Floor((now - start) * Times) > Math.Floor((before - start) * Times);
    }
}

/// <summary>
/// The sounds of one person at a higher speed of the game. The hits come faster, but the ear must not. So it lets only
/// some of them through, and their rhythm stays the normal one.
/// </summary>
public sealed class Rhythm
{
    private int _count;

    public bool Next(int speed) => _count++ % Math.Max(1, speed) == 0;
}
