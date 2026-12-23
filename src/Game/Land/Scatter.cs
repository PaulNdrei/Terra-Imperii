using Godot;

namespace Terra.Game.Land;

/// <summary>One copy of a mesh: a place, a turn, a size and a tint.</summary>
internal readonly record struct Copy(Vector3 Place, float Turn, Vector3 Size, Color Tint);

/// <summary>Draws many copies of one mesh with one draw call.</summary>
internal static class Scatter
{
    private const int Values = 16;

    public static MultiMeshInstance3D Make(Mesh mesh, Material material, IReadOnlyList<Copy> copies, float begin, float end, bool shadow)
    {
        var values = new float[copies.Count * Values];
        for (var i = 0; i < copies.Count; i++)
        {
            var copy = copies[i];
            var basis = new Basis(Vector3.Up, copy.Turn);
            var (x, y, z) = (basis.X * copy.Size.X, basis.Y * copy.Size.Y, basis.Z * copy.Size.Z);
            ReadOnlySpan<float> one =
            [
                x.X, y.X, z.X, copy.Place.X,
                x.Y, y.Y, z.Y, copy.Place.Y,
                x.Z, y.Z, z.Z, copy.Place.Z,
                copy.Tint.R, copy.Tint.G, copy.Tint.B, copy.Tint.A,
            ];
            one.CopyTo(values.AsSpan(i * Values));
        }
        var many = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            UseColors = true,
            Mesh = mesh,
            InstanceCount = copies.Count,
        };
        many.Buffer = values;
        return new MultiMeshInstance3D
        {
            Multimesh = many,
            MaterialOverride = material,
            VisibilityRangeBegin = begin,
            VisibilityRangeEnd = end,
            CastShadow = shadow ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off,
        };
    }
}
