using Godot;
using Vector3 = System.Numerics.Vector3;
using Vector4 = System.Numerics.Vector4;

namespace Terra.Game.People;

/// <summary>What the camera sees.</summary>
internal sealed class Sight
{
    private readonly Vector4[] _planes;
    private readonly Vector3 _eye;
    private readonly float _pixels;

    public Sight(Camera3D camera, Viewport viewport)
    {
        // The planes look out of the picture.
        _planes = [.. camera.GetFrustum().Select(plane => new Vector4(plane.Normal.X, plane.Normal.Y, plane.Normal.Z, plane.D))];
        var eye = camera.GlobalPosition;
        _eye = new Vector3(eye.X, eye.Y, eye.Z);
        var height = viewport.GetVisibleRect().Size.Y;
        var screen = viewport is Window window ? window.Size.Y : height;
        _pixels = screen * viewport.Scaling3DScale / (2 * MathF.Tan(Mathf.DegToRad(camera.Fov) / 2));
    }

    public bool Sees(Vector3 place, float around)
    {
        foreach (var plane in _planes)
        {
            if ((plane.X * place.X) + (plane.Y * place.Y) + (plane.Z * place.Z) - plane.W > around)
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>The height in pixels of a thing at a place.</summary>
    public float PixelsOf(Vector3 place, float height) => height * _pixels / MathF.Max(0.1f, Vector3.Distance(_eye, place));
}
