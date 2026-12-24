using System.Numerics;

namespace Terra.Play.Life;

/// <summary>
/// An animal that runs away. It is gone when nobody sees it any more: outside of the picture, or only some pixels tall.
/// An animal that stays in sight for long fades softly. It never gets small.
/// </summary>
public sealed class Flight
{
    /// <summary>The seconds that a fade takes.</summary>
    public const float FadeSeconds = 1.5f;

    private const float MostSeconds = 14;
    private const float UnseenSeconds = 0.8f;
    private const float FewPixels = 5;

    // How far it looks for water and houses, in metres, and the turns that it tries when they are in its way.
    private static readonly float[] Ahead = [5, 11, 18, 27];
    private static readonly float[] Turns = [0, 0.35f, -0.35f, 0.7f, -0.7f, 1.1f, -1.1f, 1.6f, -1.6f, 2.2f, -2.2f];

    private float _seconds;
    private float _unseen;

    public bool Runs { get; private set; }

    /// <summary>The animal is gone, and its herd can look for a new home.</summary>
    public bool IsOver { get; private set; }

    /// <summary>From 1 to 0 while the animal fades.</summary>
    public float Shown { get; private set; } = 1;

    public void Start()
    {
        if (!IsOver)
        {
            Runs = true;
        }
    }

    /// <summary>The way ends here, for example before a house, so the fade begins now.</summary>
    public void Hide() => _seconds = Runs ? MathF.Max(_seconds, MostSeconds) : _seconds;

    /// <summary>A new animal, or the end when it found no place.</summary>
    public void Reset(bool isOver = false) => (Runs, IsOver, Shown, _seconds, _unseen) = (false, isOver, isOver ? 0 : 1, 0, 0);

    /// <summary>`pixels` is the height of the animal in the picture, or 0 when it is outside.</summary>
    public void Follow(float seconds, float pixels)
    {
        if (!Runs)
        {
            return;
        }
        _seconds += seconds;
        _unseen = pixels < FewPixels ? _unseen + seconds : 0;
        Shown = _seconds > MostSeconds ? MathF.Max(0, Shown - (seconds / FadeSeconds)) : Shown;
        if (_unseen > UnseenSeconds || Shown <= 0)
        {
            Reset(isOver: true);
        }
    }

    /// <summary>
    /// The way that an animal takes: away from the danger, or beside the water and the houses. `away` has the length 1.
    /// Null when no way is free.
    /// </summary>
    public static Vector2? Way(Vector2 at, Vector2 away, Func<Vector2, bool> isFree)
    {
        foreach (var turn in Turns)
        {
            var way = Vector2.Transform(away, Matrix3x2.CreateRotation(turn));
            if (Ahead.All(far => isFree(at + (way * far))))
            {
                return way;
            }
        }
        return null;
    }
}
