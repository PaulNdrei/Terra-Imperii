namespace Terra.Play.Hearing;

/// <summary>How many sounds of the world play at the same time.</summary>
public static class VoiceLimit
{
    public const int Most = 24;

    /// <summary>Of the small ones, such as steps.</summary>
    public const int MostSmall = 6;
}

/// <summary>
/// The sounds of the world that play now. There is a limit, because more of them are only noise. The nearest ones win. A
/// sound that lasts, such as a river, takes a place too, but it never loses it: a river that stops is a fault, and a
/// missing hammer is not.
/// </summary>
/// <param name="most">The most sounds at the same time.</param>
/// <param name="mostSmall">
/// The most small ones of them. A hundred people walk all the time, and their steps must leave room for the work.
/// </param>
/// <param name="distance">How far a sound is from the ear now.</param>
public sealed class Voices<T>(int most, int mostSmall, Func<T, float> distance)
    where T : class
{
    private readonly HashSet<T> _lasting = [];
    private readonly HashSet<T> _short = [];
    private readonly HashSet<T> _small = [];

    public int Count => _lasting.Count + _short.Count;

    /// <summary>Asks for a place for a short sound. With no place, a farther sound must stop, or the answer is false.</summary>
    /// <param name="far">The distance of the new sound.</param>
    /// <param name="isSmall">It is one of the small sounds, such as a step.</param>
    /// <param name="loser">The sound that must stop now, or null.</param>
    public bool HasRoom(float far, bool isSmall, out T? loser)
    {
        loser = null;
        var isCrowded = isSmall && _small.Count >= mostSmall;
        if (Count < most && !isCrowded)
        {
            return true;
        }
        if ((isCrowded ? _small : _short).MaxBy(distance) is not { } last || distance(last) <= far)
        {
            return false;
        }
        End(last);
        loser = last;
        return true;
    }

    /// <summary>A short sound begins. Ask <see cref="HasRoom"/> first.</summary>
    public void Begin(T voice, bool isSmall)
    {
        _short.Add(voice);
        if (isSmall)
        {
            _small.Add(voice);
        }
    }

    /// <summary>A sound that lasts begins. The result is a short sound that must stop for it, or null.</summary>
    public T? Hold(T voice)
    {
        if (!_lasting.Add(voice) || Count <= most || _short.MaxBy(distance) is not { } last)
        {
            return null;
        }
        End(last);
        return last;
    }

    /// <summary>The sound is over, or nobody hears it.</summary>
    public void End(T voice)
    {
        _short.Remove(voice);
        _small.Remove(voice);
        _lasting.Remove(voice);
    }
}
