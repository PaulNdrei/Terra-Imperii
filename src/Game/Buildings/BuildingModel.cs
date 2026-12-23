using Godot;
using Terra.Play.Build;
using Terra.Sim.Buildings;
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

    private static readonly Dictionary<BuildingType, BuildingModel> Known = [];

    private readonly Dictionary<string, Mesh> _parts = [];
    private readonly Dictionary<string, Transform3D> _markers = [];

    private BuildingModel(BuildingType type)
    {
        var scene = GD.Load<PackedScene>($"res://Buildings/Models/{ModelNames.Of(type)}.glb").Instantiate<Node3D>();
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
        var kind = BuildingKinds.Of(type);
        var body = _parts["Body"].GetAabb();
        var whole = body.Merge(_parts["Roof"].GetAabb());
        var (width, depth) = (kind.Width * SimLand.CellSize / 1000f, kind.Depth * SimLand.CellSize / 1000f);
        // The roof counts too, else it goes into the roof of a neighbor.
        var size = Mathf.Clamp(Mathf.Min(width / whole.Size.X, depth / whole.Size.Z), Smallest, Largest);
        var middle = whole.GetCenter();
        var aside = 0f;
        switch (type)
        {
            case BuildingType.Store:
                // Wood stands at its right side and stone at its left side, so the walls leave a strip free there.
                (size, aside) = (0.85f, -0.33f + (middle.X * 0.85f));
                break;
            case BuildingType.Hut:
                // The wood for the fire stands at the left.
                aside = (width / 2) - ((whole.End.X - middle.X) * size);
                break;
        }

        // The middle of the model goes to the middle of the site.
        Fit = new(Basis.FromScale(Vector3.One * size), (new Vector3(-middle.X, 0, -middle.Z) * size) + new Vector3(aside, 0, 0));
        var below = Fit * body;
        Ground = new Rect2(below.Position.X, below.Position.Z, below.Size.X, below.Size.Z);
        var roof = Fit * _parts["Roof"].GetAabb();
        Height = roof.End.Y;
        Room = new Rect2(roof.Position.X, roof.Position.Z, roof.Size.X, roof.Size.Z).Grow(-Eave);
    }

    /// <summary>From the model to its site.</summary>
    public Transform3D Fit { get; }

    /// <summary>The ground that the building covers, around the middle of the site. Y is south.</summary>
    public Rect2 Ground { get; }

    public float Height { get; }

    /// <summary>The ground under the roof, without the edge that hangs over the walls. Y is south.</summary>
    public Rect2 Room { get; }

    public static BuildingModel Of(BuildingType type) =>
        Known.TryGetValue(type, out var model) ? model : Known[type] = new(type);

    /// <summary>The part, or null when the model has none. A well has no interior.</summary>
    public Mesh? Part(string name) => _parts.GetValueOrDefault(name);

    /// <summary>A place of the model on its site, such as "Door". It is the middle when the model has no such place.</summary>
    public Transform3D Marker(string name) => _markers.TryGetValue(name, out var place) ? Fit * place : Transform3D.Identity;

    /// <summary>All places of the model on its site, with their names.</summary>
    public IEnumerable<KeyValuePair<string, Transform3D>> Markers => _markers.Select(item => KeyValuePair.Create(item.Key, Fit * item.Value));

    /// <summary>The place of a worker. With more workers than places, two share one.</summary>
    public Transform3D Work(int number)
    {
        var count = 0;
        while (_markers.ContainsKey($"Work{count + 1}"))
        {
            count++;
        }
        return Marker($"Work{(number % Math.Max(1, count)) + 1}");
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
