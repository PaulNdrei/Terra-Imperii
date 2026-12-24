using Godot;
using Terra.Game.Buildings;

namespace Terra.Game.Goods;

/// <summary>The last goods of a site, which are now in the walls. They go away softly while the building grows.</summary>
internal sealed partial class UsedGoods : MultiMeshInstance3D
{
    private const float Seconds = 1.6f;

    private float _shown = 1;

    public UsedGoods(Mesh mesh, float[] places, int values, Paints paints)
    {
        Multimesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = mesh, InstanceCount = places.Length / values, Buffer = places };
        MaterialOverride = paints.Fading;
    }

    public override void _Process(double delta)
    {
        _shown -= (float)delta / Seconds;
        SetInstanceShaderParameter("shown", _shown);
        if (_shown <= 0)
        {
            QueueFree();
        }
    }
}
