using Godot;
using Terra.Game.Shell;
using Terra.Play.Loading;

namespace Terra.Game.Land;

/// <summary>
/// Looks at all groups of copies in each picture, after the camera moved. One node for all of them is much cheaper
/// than one call of Godot for each group.
/// </summary>
internal sealed partial class DetailWatch : Node
{
    private static readonly StringName Clock = "change_clock";
    private static readonly StringName NearLook = "near_look";
    private readonly List<DetailCopies> _all = [];
    private float _now;
    private float _reach;

    public DetailWatch()
    {
        ProcessPriority = 100;
    }

    public void Add(DetailCopies copies) => _all.Add(copies);

    public void Remove(DetailCopies copies) => _all.Remove(copies);

    /// <summary>The first look at all groups. It makes the copies that the camera sees, so it takes long.</summary>
    public IEnumerable<WorkStep> Begin()
    {
        if (GetViewport().GetCamera3D() is not { } camera)
        {
            yield break;
        }
        var eye = camera.GlobalPosition;
        foreach (var copies in _all.ToArray())
        {
            copies.Follow(new(eye.X, eye.Y, eye.Z), _now, Picture.Details.PlantReach);
            yield return LoadingBar.City;
        }
    }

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
        foreach (var copies in _all)
        {
            copies.Follow(new(eye.X, eye.Y, eye.Z), _now, reach);
        }
    }
}
