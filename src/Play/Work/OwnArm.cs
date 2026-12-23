using System.Numerics;

namespace Terra.Play.Work;

/// <summary>
/// The upper arm of the player's own body, for a camera at the eyes. The hands are higher and farther than in life, so
/// that the player sees them, and the true shoulder would be in the picture. So the upper arm goes from the elbow to a
/// shoulder that moves with the camera and is always beside the picture.
/// </summary>
public static class OwnArm
{
    /// <summary>The shoulder in the space of the camera: X is to the right, Y is up and Z is to the back.</summary>
    /// <param name="isLeft">The left arm.</param>
    public static Vector3 Shoulder(bool isLeft) => new(isLeft ? -0.3f : 0.3f, -0.28f, 0.05f);

    /// <summary>Moves the skin of an upper arm from the rest pose, so that it goes from the shoulder to the elbow.</summary>
    /// <param name="restShoulder">The shoulder in the rest pose.</param>
    /// <param name="restElbow">The elbow in the rest pose.</param>
    /// <param name="turn">The turn of the lower arm. The upper arm gets the same twist, so the elbow stays round.</param>
    /// <param name="shoulder">Where the shoulder must be.</param>
    /// <param name="elbow">Where the elbow is.</param>
    public static Matrix4x4 Upper(Vector3 restShoulder, Vector3 restElbow, Quaternion turn, Vector3 shoulder, Vector3 elbow)
    {
        var rest = restElbow - restShoulder;
        var way = elbow - shoulder;
        var (bone, longer) = (Vector3.Normalize(rest), way.Length() / rest.Length());

        // Longer along the bone only, so the arm does not get thicker.
        var stretch = Matrix4x4.Identity;
        for (var row = 0; row < 3; row++)
        {
            for (var column = 0; column < 3; column++)
            {
                stretch[row, column] += (longer - 1) * bone[row] * bone[column];
            }
        }
        var whole = Between(Vector3.Transform(bone, turn), Vector3.Normalize(way)) * turn;
        return Matrix4x4.CreateTranslation(-restShoulder) * stretch * Matrix4x4.CreateFromQuaternion(whole) * Matrix4x4.CreateTranslation(shoulder);
    }

    // The shortest turn from one direction to another.
    private static Quaternion Between(Vector3 from, Vector3 to)
    {
        var turn = new Quaternion(Vector3.Cross(from, to), 1 + Vector3.Dot(from, to));
        return turn.LengthSquared() < 1e-6f ? Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.PI) : Quaternion.Normalize(turn);
    }
}
