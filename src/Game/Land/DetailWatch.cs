using Godot;
using Terra.Game.Shell;
using Terra.Play.Details;
using Vector4 = System.Numerics.Vector4;

namespace Terra.Game.Land;

/// <summary>
/// Looks at all groups of copies in each picture, after the camera moved. One node for all of them is much cheaper
/// than one call of Godot for each group.
/// </summary>
/// <param name="light">The direction from the ground to the sun or the moon, and the distance from the camera that has shadows.</param>
internal sealed partial class DetailWatch(Func<(Vector3 To, float Reach)> light) : Node
{
    // No ground is lower than this many metres below the sea. A shadow on a lower place would be under the ground.
    private const float Deepest = 5;

    private static readonly StringName Clock = "change_clock";
    private static readonly StringName NearLook = "near_look";
    private readonly List<DetailCopies> _all = [];
    private float _now;
    private float _reach;

    public DetailWatch()
        : this(() => (Vector3.Up, 0))
    {
    }

    // After the camera moved and the sun has its place.
    public override void _Ready() => ProcessPriority = 100;

    public void Add(DetailCopies copies) => _all.Add(copies);

    public void Remove(DetailCopies copies) => _all.Remove(copies);

    public override void _Process(double delta)
    {
        _now += (float)delta;
        RenderingServer.GlobalShaderParameterSet(Clock, _now);
        if (GetViewport().GetCamera3D() is not { } camera)
        {
            return;
        }
        var (eye, reach) = (camera.GlobalPosition, Picture.Details.PlantReach);
        if (reach != _reach)
        {
            _reach = reach;
            RenderingServer.GlobalShaderParameterSet(NearLook, NearLeaves.LookAt(reach));
        }
        var (toLight, dark) = light();
        var ahead = -camera.GlobalBasis.Z;
        var space = new ViewSpace(
            [.. camera.GetFrustum().Select(plane => Side(plane.Normal, plane.D))],
            [Side(ahead, ahead.Dot(eye) + dark), Side(Vector3.Down, Deepest)],
            new(toLight.X, toLight.Y, toLight.Z));
        foreach (var copies in _all)
        {
            copies.Follow(new(eye.X, eye.Y, eye.Z), _now, reach, space);
        }
    }

    private static Vector4 Side(Vector3 way, float distance) => new(way.X, way.Y, way.Z, distance);
}
