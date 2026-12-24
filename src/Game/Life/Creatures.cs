using Godot;
using Terra.Game.Land;

namespace Terra.Game.Life;

/// <summary>What an animal does now, for the shader: see `creature.gdshader`. For a sheep, `Bend` is the part of the wool that is gone.</summary>
internal readonly record struct Pose(float Beat, float Strength, float Fold = 0, float Bend = 0);

/// <summary>Animals of one kind. One draw call shows all of them.</summary>
internal sealed partial class Creatures : MultiMeshInstance3D
{
    public Creatures(LandView land, Mesh mesh, int count, bool shadow = false, Vector3 neck = default, bool wool = false)
    {
        var paint = land.Paint("res://Life/creature.gdshader");
        paint.SetShaderParameter("neck", neck);
        paint.SetShaderParameter("wool", wool ? 1f : 0f);
        Multimesh = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            UseCustomData = true,
            Mesh = mesh,
            InstanceCount = count,
        };
        MaterialOverride = paint;
        CastShadow = shadow ? ShadowCastingSetting.On : ShadowCastingSetting.Off;
        CustomAabb = new Aabb(Vector3.One * -3000, Vector3.One * 6000);
        for (var i = 0; i < count; i++)
        {
            Hide(i);
        }
    }

    /// <summary>Shows one animal that looks along `way`.</summary>
    public void Set(int index, Vector3 place, Vector3 way, float size, Pose pose, float roll = 0)
    {
        var up = Mathf.Abs(way.Normalized().Y) > 0.98f ? Vector3.Right : Vector3.Up;
        var basis = Basis.LookingAt(way.LengthSquared() < 1e-6f ? Vector3.Forward : way, up) * new Basis(Vector3.Back, roll);
        Multimesh.SetInstanceTransform(index, new(basis.Scaled(Vector3.One * size), place));
        Multimesh.SetInstanceCustomData(index, new(pose.Beat, pose.Strength, pose.Fold, pose.Bend));
    }

    public void Hide(int index) => Multimesh.SetInstanceTransform(index, new(Basis.FromScale(Vector3.One * 1e-4f), new(0, -50, 0)));
}
