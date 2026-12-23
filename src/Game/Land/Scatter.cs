using Godot;

namespace Terra.Game.Land;

/// <summary>One copy of a mesh: a place, a turn, a size and a tint. Only flowers have a petal color.</summary>
internal readonly record struct Copy(Vector3 Place, float Turn, Vector3 Size, Color Tint, Color Petal = default);

/// <summary>Draws many copies of one mesh with one draw call.</summary>
internal static class Scatter
{
    private const int Values = 16;

    public static MultiMeshInstance3D Make(Mesh mesh, Material material, IReadOnlyList<Copy> copies, float begin, float end, GeometryInstance3D.ShadowCastingSetting shadow, Mesh? largest = null)
    {
        var petals = copies.Any(copy => copy.Petal.A > 0);
        var size = petals ? Values + 4 : Values;
        var values = new float[copies.Count * size];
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
            one.CopyTo(values.AsSpan(i * size));
            if (petals)
            {
                var place = (i * size) + Values;
                (values[place], values[place + 1], values[place + 2], values[place + 3]) = (copy.Petal.R, copy.Petal.G, copy.Petal.B, 1);
            }
        }
        var many = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            UseColors = true,
            UseCustomData = petals,
            Mesh = mesh,
            InstanceCount = copies.Count,
        };
        many.Buffer = values;
        return new MultiMeshInstance3D
        {
            Multimesh = many,
            MaterialOverride = material,
            CustomAabb = Around(copies, (largest ?? mesh).GetAabb()),
            VisibilityRangeBegin = begin,
            VisibilityRangeEnd = end,
            CastShadow = shadow,
        };
    }

    // Godot measures the distance of a detail from the middle of its box. Every detail of the same copies needs the
    // same box. If not, at some distances none of them is visible.
    private static Aabb Around(IReadOnlyList<Copy> copies, Aabb shape)
    {
        var box = new Aabb(copies[0].Place, Vector3.Zero);
        var size = 0f;
        foreach (var copy in copies)
        {
            box = box.Expand(copy.Place);
            size = Mathf.Max(size, Mathf.Max(copy.Size.X, copy.Size.Y));
        }
        // The copies turn, so the side of the shape can point to each direction.
        var reach = size * Mathf.Max(Mathf.Max(-shape.Position.X, shape.End.X), Mathf.Max(-shape.Position.Z, shape.End.Z)) * 1.3f;
        var low = new Vector3(-reach, shape.Position.Y * size, -reach);
        var high = new Vector3(reach, shape.End.Y * size, reach);
        return new(box.Position + low, box.Size + high - low);
    }
}
