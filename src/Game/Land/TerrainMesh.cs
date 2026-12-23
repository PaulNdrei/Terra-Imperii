using Godot;

namespace Terra.Game.Land;

/// <summary>The meshes of the ground. They have less detail with more distance from the map and from the camera.</summary>
internal static class TerrainMesh
{
    // The distances where the ground of the map changes its detail.
    private const float NearEnd = 300;
    private const float RimEnd = 420;

    public static void Build(Node3D parent, Relief relief, Material material)
    {
        var map = relief.Land.Columns;
        const int near = 64;
        List<(int Column, int Row, int Cells, int Step, float Begin, float End)> pieces = [];
        void Square(int from, int to, int holeFrom, int holeTo, int cells, int step, float begin, float end)
        {
            for (var row = from; row < to; row += cells)
            {
                for (var column = from; column < to; column += cells)
                {
                    if (column < holeFrom || row < holeFrom || column >= holeTo || row >= holeTo)
                    {
                        pieces.Add((column, row, cells, step, begin, end));
                    }
                }
            }
        }
        const int rim = 2 * near;
        Square(0, map, 0, 0, near, 1, 0, NearEnd);
        Square(0, map, 0, 0, near, 2, NearEnd, 0);
        Square(-rim, map + rim, 0, map, near, 2, 0, RimEnd);
        Square(-rim, map + rim, 0, map, near, 4, RimEnd, 0);
        Square(-4 * rim, map + (4 * rim), -rim, map + rim, 2 * near, 8, 0, 0);
        var middle = map + (8 * rim);
        Square((-4 * rim) - middle, map + (4 * rim) + middle, -4 * rim, map + (4 * rim), middle, 32, 0, 0);

        var arrays = new Godot.Collections.Array[pieces.Count];
        Parallel.For(0, pieces.Count, i => arrays[i] = Piece(relief, pieces[i].Column, pieces[i].Row, pieces[i].Cells, pieces[i].Step));
        for (var i = 0; i < pieces.Count; i++)
        {
            var mesh = new ArrayMesh();
            mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays[i]);
            parent.AddChild(new MeshInstance3D
            {
                Mesh = mesh,
                MaterialOverride = material,
                VisibilityRangeBegin = pieces[i].Begin,
                VisibilityRangeEnd = pieces[i].End,
                CastShadow = pieces[i].Step > 4 ? GeometryInstance3D.ShadowCastingSetting.Off : GeometryInstance3D.ShadowCastingSetting.On,
            });
        }
    }

    private static Godot.Collections.Array Piece(Relief relief, int column, int row, int cells, int step)
    {
        var side = cells / step;
        var wide = side + 3;
        var points = new Vector3[wide * wide];
        var normals = new Vector3[wide * wide];
        var faces = new int[(side + 2) * (side + 2) * 6];

        // The first and the last line are a skirt: they go down, and hide the gap to a piece with other detail.
        for (var i = 0; i < points.Length; i++)
        {
            var (across, down) = ((i % wide) - 1, (i / wide) - 1);
            var (x, z) = (Math.Clamp(across, 0, side), Math.Clamp(down, 0, side));
            var (c, r) = (column + (x * step), row + (z * step));
            var skirt = x != across || z != down ? 1.5f * step : 0;
            points[i] = new(c * Relief.Cell, Low(relief, c, r, step) - skirt, r * Relief.Cell);
            normals[i] = relief.Normal(c, r, step);
        }
        var next = 0;
        for (var down = 0; down < side + 2; down++)
        {
            for (var across = 0; across < side + 2; across++)
            {
                var (a, b) = ((down * wide) + across, (down * wide) + across + 1);
                var (c, d) = (a + wide, b + wide);
                (faces[next], faces[next + 1], faces[next + 2]) = (a, b, c);
                (faces[next + 3], faces[next + 4], faces[next + 5]) = (b, d, c);
                next += 6;
            }
        }
        var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = points;
        arrays[(int)Mesh.ArrayType.Normal] = normals;
        arrays[(int)Mesh.ArrayType.Index] = faces;
        return arrays;
    }

    // With few corners, the ground can cover the river between them. So a corner next to water takes the lowest height.
    private static float Low(Relief relief, int column, int row, int step)
    {
        var height = relief.Height(column, row);
        if (step is 1 or > 8)
        {
            return height;
        }
        var (lowest, wet) = (height, false);
        for (var r = row - (step / 2); r <= row + (step / 2); r++)
        {
            for (var c = column - (step / 2); c <= column + (step / 2); c++)
            {
                wet |= relief.Depth(c, r) > 0;
                lowest = Mathf.Min(lowest, relief.Height(c, r));
            }
        }
        return wet ? lowest : height;
    }
}
