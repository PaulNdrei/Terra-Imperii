using Godot;

namespace Terra.Game.World;

/// <summary>
/// Shows things for the first frames, too small to see, and then removes them. So the card knows their materials
/// before the game needs them, and the picture does not stop later.
/// </summary>
internal sealed partial class WarmUp : Node3D
{
    public WarmUp(params GeometryInstance3D[] things)
    {
        foreach (var thing in things)
        {
            thing.CustomAabb = new Aabb(Vector3.One * -3000, Vector3.One * 6000);
            AddChild(thing);
        }
        Transform = new(Basis.FromScale(Vector3.One * 1e-4f), Vector3.Down * 50);
    }

    public override void _Process(double delta)
    {
        if (Engine.GetProcessFrames() >= DayLight.WarmFrames)
        {
            QueueFree();
        }
    }
}
