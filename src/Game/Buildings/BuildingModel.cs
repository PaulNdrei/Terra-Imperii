using Godot;
using Terra.Play.Build;
using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;
using SimLand = Terra.Sim.Terrain.Land;

namespace Terra.Game.Buildings;

/// <summary>The meshes and the places of one kind of building. Each building of the kind uses the same ones.</summary>
internal sealed class BuildingModel
{
    // A model can be a little smaller or larger than its site.
    // The part of a roof before the wall, in metres.
    private const float Eave = 0.45f;

    private const float Smallest = 0.8f;
    private const float Largest = 1.12f;

    private static readonly Dictionary<(BuildingType, Civilization), BuildingModel> Known = [];

    private readonly Dictionary<string, Mesh> _parts = [];
    private readonly Dictionary<string, Transform3D> _markers = [];

    private BuildingModel(BuildingType type, Civilization builders)
    {
        Name = ModelNames.Of(type, builders);
        var scene = GD.Load<PackedScene>($"res://Buildings/Models/{Name}.glb").Instantiate<Node3D>();
        foreach (var node in scene.GetChildren().OfType<Node3D>())
        {
            if (node is MeshInstance3D part)
            {
                _parts[node.Name] = part.Mesh;
            }
            else
            {
                _markers[node.Name] = node.Transform;
            }
        }
        scene.Free();
        var kind = BuildingKinds.Of(type, builders);
        var body = _parts["Body"].GetAabb();
        var (width, depth) = (kind.Width * SimLand.CellSize / 1000f, kind.Depth * SimLand.CellSize / 1000f);
        var size = Mathf.Clamp(Mathf.Min(width / body.Size.X, depth / body.Size.Z), Smallest, Largest);
        var middle = body.GetCenter();

        // The middle of the body goes to the middle of the site.
        Fit = new(Basis.FromScale(Vector3.One * size), new Vector3(-middle.X, 0, -middle.Z) * size);
        Ground = new Rect2(-body.Size.X * size / 2, -body.Size.Z * size / 2, body.Size.X * size, body.Size.Z * size);
        var roof = Fit * _parts["Roof"].GetAabb();
        Height = roof.End.Y;
        Room = new Rect2(roof.Position.X, roof.Position.Z, roof.Size.X, roof.Size.Z).Grow(-Eave);
    }

    /// <summary>The name of the file, such as "egypt/house".</summary>
    public string Name { get; }

    /// <summary>From the model to its site.</summary>
    public Transform3D Fit { get; }

    /// <summary>The ground that the building covers, around the middle of the site. Y is south.</summary>
    public Rect2 Ground { get; }

    public float Height { get; }

    /// <summary>The ground under the roof, without the edge that hangs over the walls. Y is south.</summary>
    public Rect2 Room { get; }

    public static BuildingModel Of(BuildingType type, Civilization builders) =>
        Known.TryGetValue((type, builders), out var model) ? model : Known[(type, builders)] = new(type, builders);

    /// <summary>The part, or null when the model has none. A well has no interior.</summary>
    public Mesh? Part(string name) => _parts.GetValueOrDefault(name);

    /// <summary>A place of the model on its site, such as "Door". It is the middle when the model has no such place.</summary>
    public Transform3D Marker(string name) => _markers.TryGetValue(name, out var place) ? Fit * place : Transform3D.Identity;

    /// <summary>All places of the model on its site, with their names.</summary>
    public IEnumerable<KeyValuePair<string, Transform3D>> Markers => _markers.Select(item => KeyValuePair.Create(item.Key, Fit * item.Value));

    /// <summary>The place of a worker. With more workers than places, two share one.</summary>
    public Transform3D Work(int number) => Marker($"Work{(number % Math.Max(1, Count("Work"))) + 1}");

    /// <summary>The number of places with this name, such as "Bed" for "Bed1" and "Bed2".</summary>
    public int Count(string name)
    {
        var count = 0;
        while (_markers.ContainsKey($"{name}{count + 1}"))
        {
            count++;
        }
        return count;
    }

    /// <summary>The turn around the vertical axis for a side of the front: south, west, north or east.</summary>
    public static float Angle(int turn) => turn switch
    {
        1 => -Mathf.Pi / 2,
        2 => Mathf.Pi,
        3 => Mathf.Pi / 2,
        _ => 0,
    };
}
