using System.Numerics;

namespace Terra.Play.Details;

/// <summary>The space that the camera shows now, and the larger space with everything that throws a shadow into it.</summary>
public sealed class ViewSpace
{
    private readonly Vector4[] _picture;
    private readonly Vector4[] _shadows;

    /// <param name="picture">The sides of the picture: a direction that looks out of it, and its distance from the zero point.</param>
    /// <param name="shown">More sides of the space where a shadow can be seen, such as the lowest ground.</param>
    /// <param name="toLight">The direction from the ground to the sun or the moon.</param>
    public ViewSpace(Vector4[] picture, Vector4[] shown, Vector3 toLight)
    {
        _picture = picture;
        float Facing(Vector4 side) => Vector3.Dot(new(side.X, side.Y, side.Z), toLight);

        // The space goes on to the light, so the sides that look to the light go away. Each of them leaves its edges with
        // the other sides. From there, a new side goes along the light. It is the mix of both that does not face the light.
        Vector4[] all = [.. picture, .. shown];
        var lit = all.Where(side => Facing(side) > 0).ToArray();
        var kept = all.Where(side => Facing(side) <= 0).ToArray();
        _shadows =
        [
            .. kept,
            .. lit.SelectMany(one => kept.Select(other => (one * -Facing(other)) + (other * Facing(one))))
                .Select(side => (Side: side, Length: new Vector3(side.X, side.Y, side.Z).Length()))
                .Where(item => item.Length > 1e-4f).Select(item => item.Side / item.Length),
        ];
    }

    public ReadOnlySpan<Vector4> Picture => _picture;

    public ReadOnlySpan<Vector4> Shadows => _shadows;
}
