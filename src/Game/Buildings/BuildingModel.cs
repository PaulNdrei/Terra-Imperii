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
    private Vector3[]? _faces;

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

    /// <summary>How far the walls or the rock are from a place on the site, or null. It looks at each triangle.</summary>
    /// <param name="from">A place on the site.</param>
    /// <param name="way">The direction, 1 long.</param>
    public float? FarTo(Vector3 from, Vector3 way)
    {
        _faces ??= [.. _parts["Body"].GetFaces().Select(corner => Fit * corner)];
        float? nearest = null;
        for (var i = 0; i < _faces.Length; i += 3)
        {
            var (one, two) = (_faces[i + 1] - _faces[i], _faces[i + 2] - _faces[i]);
            var across = way.Cross(two);
            var size = one.Dot(across);
            if (Mathf.Abs(size) < 1e-7f)
            {
                continue;
            }
            var to = from - _faces[i];
            var (u, turned) = (to.Dot(across) / size, to.Cross(one));
            var (v, far) = (way.Dot(turned) / size, two.Dot(turned) / size);
            if (u >= 0 && v >= 0 && u + v <= 1 && far > 0 && far < (nearest ?? float.MaxValue))
            {
                nearest = far;
            }
        }
        return nearest;
    }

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
