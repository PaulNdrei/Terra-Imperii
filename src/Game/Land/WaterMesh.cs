using Godot;

namespace Terra.Game.Land;

/// <summary>The surface of the sea and the river. Wide water gets large squares, and a shore gets small ones.</summary>
internal static class WaterMesh
{
    private const int Largest = 32;
    private const float Horizon = 9000;

    public static void Build(Node3D parent, Relief relief, Material material)
    {
        var tool = new SurfaceTool();
        tool.Begin(Mesh.PrimitiveType.Triangles);
        for (var row = -Relief.Border; row < relief.Size - Relief.Border - 1; row += Largest)
        {
            for (var column = -Relief.Border; column < relief.Size - Relief.Border - 1; column += Largest)
            {
                Cover(tool, relief, column, row, Largest);
            }
        }

        // Around the known area there is only sea. The far land is higher, so it covers the rest.
        var from = -Relief.Border * Relief.Cell;
        var to = (relief.Size - Relief.Border) * Relief.Cell;
        Square(tool, from - Horizon, from - Horizon, from, to + Horizon);
        Square(tool, to, from - Horizon, to + Horizon, to + Horizon);
        Square(tool, from, from - Horizon, to, from);
        Square(tool, from, to, to, to + Horizon);
        parent.AddChild(new MeshInstance3D
        {
            Mesh = tool.Commit(),
            MaterialOverride = material,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });
    }

    private static void Cover(SurfaceTool tool, Relief relief, int column, int row, int cells)
    {
        var (wet, open) = (false, true);
        for (var r = row; r <= row + cells; r++)
        {
            for (var c = column; c <= column + cells; c++)
            {
                var depth = relief.Depth(c, r);
                wet |= depth > 0;
                open &= depth > 0 && Mathf.Abs(relief.Height(c, r) + depth) < 0.001f;
            }
        }
        if (!wet)
        {
            return;
        }
        if (open)
        {
            Square(tool, column * Relief.Cell, row * Relief.Cell, (column + cells) * Relief.Cell, (row + cells) * Relief.Cell);
            return;
        }
        if (cells > 1)
        {
            var half = cells / 2;
            for (var i = 0; i < 4; i++)
            {
                Cover(tool, relief, column + (i % 2 * half), row + (i / 2 * half), half);
            }
            return;
        }
        Vector3 Point(int c, int r) => new(c * Relief.Cell, relief.Height(c, r) + relief.Depth(c, r), r * Relief.Cell);
        Four(tool, Point(column, row), Point(column + 1, row), Point(column, row + 1), Point(column + 1, row + 1));
    }

    private static void Square(SurfaceTool tool, float west, float north, float east, float south) =>
        Four(tool, new(west, 0, north), new(east, 0, north), new(west, 0, south), new(east, 0, south));

    private static void Four(SurfaceTool tool, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
    {
        foreach (var point in (ReadOnlySpan<Vector3>)[a, b, c, b, d, c])
        {
            tool.SetNormal(Vector3.Up);
            tool.AddVertex(point);
        }
    }
}
