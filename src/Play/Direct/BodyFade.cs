namespace Terra.Play.Direct;

/// <summary>How much of a body shows near the camera. It changes softly, and never while the camera is in the head.</summary>
public sealed class BodyFade
{
    // The camera flies fast to the eyes, and the body must be gone before it is there.
    private const float SecondsToGo = 0.07f;
    private const float SecondsToCome = 0.15f;

    private float _shown = 1;
    private bool _isAtEyes;

    /// <summary>From 0 to 1. At the own eyes it is 1, because only the arms and the things in the hands are there.</summary>
    public float Shown => _isAtEyes ? 1 : _shown;

    /// <summary>Goes on for one picture.</summary>
    /// <param name="isAtEyes">The camera is at the eyes of this body.</param>
    /// <param name="wish">How much should show: see <see cref="CameraArm.Shown"/>.</param>
    /// <param name="seconds">The time of the picture.</param>
    public void Follow(bool isAtEyes, float wish, float seconds)
    {
        // The first picture after the eyes is still in the head.
        _shown = isAtEyes || _isAtEyes ? 0 : _shown + Math.Clamp(wish - _shown, -seconds / SecondsToGo, seconds / SecondsToCome);
        _isAtEyes = isAtEyes;
    }
}
