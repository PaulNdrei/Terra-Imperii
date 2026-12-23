using Godot;

namespace Terra.Game.World;

/// <summary>A first piece of land: low poly ground, a bay and trees. The map feature replaces it.</summary>
public sealed partial class Landscape : Node3D
{
    private const int Cells = 100;
    private const float CellSize = 4f;
    private const int Trees = 900;
    private readonly FastNoiseLite _noise = new() { Seed = 12, Frequency = 0.0065f, FractalOctaves = 4 };

    public float HeightAt(float x, float z)
    {
        var hills = (_noise.GetNoise2D(x, z) * 26f) + 5f;
        var coast = Mathf.SmoothStep(-150f, -60f, x + (z * 0.25f));
        return Mathf.Lerp(-7f, Mathf.Max(hills, 0.6f), coast);
    }

    public override void _Ready()
    {
        var ground = Painted(1f);
        AddChild(new MeshInstance3D { Mesh = Ground(), MaterialOverride = ground });
        AddChild(new MeshInstance3D
        {
            Mesh = new PlaneMesh { Size = new Vector2(1600, 1600) },
            MaterialOverride = new StandardMaterial3D
            {
                AlbedoColor = new Color(0.10f, 0.40f, 0.46f, 0.88f),
                Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                Roughness = 0.12f,
            },
        });
        AddChild(Forest());
    }

    private static StandardMaterial3D Painted(float roughness) => new() { VertexColorUseAsAlbedo = true, VertexColorIsSrgb = true, Roughness = roughness };

    private ArrayMesh Ground()
    {
        var tool = new SurfaceTool();
        tool.Begin(Mesh.PrimitiveType.Triangles);
        tool.SetSmoothGroup(uint.MaxValue);
        const float half = Cells * CellSize / 2;
        Vector3 Point(int column, int row)
        {
            var x = (column * CellSize) - half;
            var z = (row * CellSize) - half;
            return new Vector3(x, HeightAt(x, z), z);
        }
        for (var row = 0; row < Cells; row++)
        {
            for (var column = 0; column < Cells; column++)
            {
                var (a, b, c, d) = (Point(column, row), Point(column + 1, row), Point(column, row + 1), Point(column + 1, row + 1));
                Triangle(tool, a, b, c);
                Triangle(tool, b, d, c);
            }
        }
        tool.GenerateNormals();
        return tool.Commit();
    }

    private void Triangle(SurfaceTool tool, Vector3 a, Vector3 b, Vector3 c)
    {
        var center = (a + b + c) / 3;
        var steep = 1f - Mathf.Abs((c - a).Cross(b - a).Normalized().Y);
        var grass = new Color(0.42f, 0.58f, 0.22f).Lerp(new Color(0.66f, 0.65f, 0.29f), (_noise.GetNoise2D(center.X * 3, center.Z * 3) + 1) / 2);
        var color = center.Y < 1.2f ? new Color(0.86f, 0.74f, 0.50f) : steep > 0.16f ? new Color(0.62f, 0.56f, 0.47f) : grass;
        foreach (var point in (Vector3[])[a, b, c])
        {
            tool.SetColor(color);
            tool.AddVertex(point);
        }
    }

    private MultiMeshInstance3D Forest()
    {
        var tool = new SurfaceTool();
        tool.Begin(Mesh.PrimitiveType.Triangles);
        Cone(tool, 0f, 1.6f, 0.28f, new Color(0.40f, 0.26f, 0.15f));
        Cone(tool, 1.0f, 3.0f, 1.7f, new Color(0.23f, 0.42f, 0.19f));
        Cone(tool, 2.5f, 2.8f, 1.25f, new Color(0.30f, 0.50f, 0.22f));
        tool.GenerateNormals();
        var random = new RandomNumberGenerator { Seed = 4 };
        var places = new List<Transform3D>();
        while (places.Count < Trees)
        {
            var (x, z) = (random.RandfRange(-190, 190), random.RandfRange(-190, 190));
            var y = HeightAt(x, z);
            if (y > 1.6f && _noise.GetNoise2D(x * 2, z * 2) > 0.02f)
            {
                var basis = Basis.FromEuler(new Vector3(0, random.RandfRange(0, 6), 0)).Scaled(Vector3.One * random.RandfRange(0.7f, 1.3f));
                places.Add(new Transform3D(basis, new Vector3(x, y - 0.2f, z)));
            }
        }
        var forest = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            Mesh = tool.Commit(),
            InstanceCount = places.Count,
        };
        for (var i = 0; i < places.Count; i++)
        {
            forest.SetInstanceTransform(i, places[i]);
        }
        return new MultiMeshInstance3D { Multimesh = forest, MaterialOverride = Painted(0.95f) };
    }

    private static void Cone(SurfaceTool tool, float bottom, float height, float radius, Color color)
    {
        const int sides = 7;
        tool.SetColor(color);
        tool.SetSmoothGroup(uint.MaxValue);
        for (var side = 0; side < sides; side++)
        {
            var (from, to) = (Mathf.Tau * side / sides, Mathf.Tau * (side + 1) / sides);
            tool.AddVertex(new Vector3(0, bottom + height, 0));
            tool.AddVertex(new Vector3(Mathf.Cos(from) * radius, bottom, Mathf.Sin(from) * radius));
            tool.AddVertex(new Vector3(Mathf.Cos(to) * radius, bottom, Mathf.Sin(to) * radius));
        }
    }
}
