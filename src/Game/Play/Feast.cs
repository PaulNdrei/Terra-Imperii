using Godot;

namespace Terra.Game.Play;

/// <summary>
/// The people near a place cheer for some seconds, because a wish came true. It is only a picture: the rules know nothing
/// of it, so a walker goes on.
/// </summary>
internal sealed class Feast
{
    // In metres.
    private const float Reach = 40;
    private const double Seconds = 9;

    private Vector2 _place;
    private double _left;

    public void Begin(Vector2 place) => (_place, _left) = (place, Seconds);

    public void Pass(double seconds) => _left -= seconds;

    /// <summary>The way to look for a person who cheers here, or null when there is no feast near.</summary>
    public Vector2? From(Vector2 at) => _left > 0 && at.DistanceTo(_place) is > 1 and < Reach ? _place - at : null;
}
