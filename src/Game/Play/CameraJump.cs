using Godot;

namespace Terra.Game.Camera;

/// <summary>What the controls of the play need from the camera: a quick jump, and a push from the edge of the screen.</summary>
public sealed partial class StrategyCamera
{
    /// <summary>The place that the camera looks at, in metres. Y is south.</summary>
    public Vector2 Target => _focus;

    /// <summary>The turn, the tilt and the distance, to see that the player moved the camera.</summary>
    public Vector3 Pose => Angles;

    /// <summary>Goes to a place, softly. It keeps the angle and the distance.</summary>
    public void GoTo(Vector2 place) => _focus = place.Clamp(Vector2.Zero, Vector2.One * land.MapSize);

    /// <summary>The camera itself. Another camera can take its place for some time.</summary>
    public Camera3D Eye => _camera;

    /// <summary>Goes to a place at once, while nobody looks through this camera.</summary>
    public void Jump(Vector2 place)
    {
        GoTo(place);
        (_shownFocus, _shownView) = (Focus, Angles);
        Place();
    }

    /// <summary>Moves over the ground as the keys do. X is to the right and Y is to the back.</summary>
    public void Push(Vector2 way, float seconds)
    {
        var move = new Vector3(way.X, 0, way.Y).Rotated(Vector3.Up, _turn) * _zoom * 0.9f * seconds;
        GoTo(_focus + new Vector2(move.X, move.Z));
    }
}
