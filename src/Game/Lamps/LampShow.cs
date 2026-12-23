using Godot;
using Terra.Game.Land;

namespace Terra.Game.Lamps;

/// <summary>
/// A test village with all its lamps: `--village=60` puts that many buildings around the start. It shows the light of a
/// city before the rules have one, and it measures its cost.
/// </summary>
internal static class LampShow
{
    private const float Slot = 21;

    private static readonly string[] Names =
        ["brick-house", "hut", "farm-house", "bakery", "market-stalls", "domus", "brick-house", "store", "hut", "temple", "well", "mill"];

    public static void Build(Node3D parent, LandView land, Vector2 middle, int count, LampLight light)
    {
        var paint = new StandardMaterial3D { VertexColorUseAsAlbedo = true, VertexColorIsSrgb = true, Roughness = 0.9f };
        var models = Names.Distinct().ToDictionary(name => name, name => Read($"res://Buildings/Models/{name}.glb"));
        List<Lamp> lamps = [];
        var built = 0;
        for (var i = 0; built < count && i < count * 6; i++)
        {
            // A square spiral of places: the flat and dry ones get a building.
            var ring = Mathf.CeilToInt((Mathf.Sqrt(i + 1) - 1) / 2);
            var side = i - ((2 * ring - 1) * (2 * ring - 1));
            var (part, along) = ring == 0 ? (0, 0) : (side / (2 * ring), (side % (2 * ring)) - ring + 1);
            var slot = part switch { 0 => new Vector2(ring, along), 1 => new Vector2(-along, ring), 2 => new Vector2(-ring, -along), _ => new Vector2(along, -ring) };
            var at = middle + (slot * Slot);
            Vector2[] corners = [at + new Vector2(-8, -8), at + new Vector2(8, -8), at + new Vector2(8, 8), at + new Vector2(-8, 8)];
            var heights = corners.Select(corner => land.HeightAt(corner.X, corner.Y)).ToArray();
            if (heights.Max() - heights.Min() > 3 || corners.Any(corner => land.SurfaceAt(corner.X, corner.Y) > land.HeightAt(corner.X, corner.Y)))
            {
                continue;
            }
            var (parts, markers) = models[Names[built++ % Names.Length]];
            var place = new Transform3D(new Basis(Vector3.Up, (i * 7 % 4) * Mathf.Pi / 2), new(at.X, land.HeightAt(at.X, at.Y), at.Y));
            foreach (var mesh in parts)
            {
                parent.AddChild(new MeshInstance3D { Mesh = mesh, Transform = place, MaterialOverride = paint });
            }
            land.ClearPlants(corners);
            lamps.AddRange(Lamp.OfBuilding(markers, place));
            if (built % 5 == 0)
            {
                var fire = at + new Vector2(Slot / 2, Slot / 2);
                lamps.Add(Lamp.Fire(new(fire.X, land.HeightAt(fire.X, fire.Y) + 0.35f, fire.Y)));
            }
        }
        light.Show(lamps);
        GD.Print($"VILLAGE buildings={built} lamps={lamps.Count}");
    }

    private static (List<Mesh> Parts, Dictionary<string, Transform3D> Markers) Read(string file)
    {
        var scene = GD.Load<PackedScene>(file).Instantiate();
        List<Mesh> parts = [];
        Dictionary<string, Transform3D> markers = [];
        foreach (var child in scene.GetChildren().OfType<Node3D>())
        {
            var name = child.Name.ToString();
            if (child is not MeshInstance3D shape)
            {
                markers[name] = child.Transform;
            }
            else if (name is "Body" or "Roof")
            {
                parts.Add(shape.Mesh);
            }
        }
        scene.Free();
        return (parts, markers);
    }
}
