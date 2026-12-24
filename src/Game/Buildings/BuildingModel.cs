using Godot;
using Terra.Game.Goods;
using Terra.Play.Build;
using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;
using SimLand = Terra.Sim.Terrain.Land;

namespace Terra.Game.Buildings;

/// <summary>The meshes and the places of one kind of building. Each building of the kind uses the same ones.</summary>
internal sealed class BuildingModel
{
    // The part of a roof before the wall, in metres.
    private const float Eave = 0.45f;

    // A model can be a little smaller or larger than its site.
    private const float Smallest = 0.8f;
    private const float Largest = 1.12f;

    private static readonly Dictionary<(BuildingType, Civilization), BuildingModel> Known = [];

    private readonly Dictionary<string, Mesh> _parts = [];
    private Vector3[]? _faces;

    private BuildingModel(BuildingType type, Civilization builders)
    {
        Name = ModelNames.Of(type, builders);
        var markers = new Dictionary<string, Transform3D>();
        var scene = GD.Load<PackedScene>($"res://Buildings/Models/{Name}.glb").Instantiate<Node3D>();
        foreach (var node in scene.GetChildren().OfType<Node3D>())
        {
            if (node is MeshInstance3D part)
            {
                _parts[node.Name] = part.Mesh;
            }
            else
            {
                markers[node.Name] = node.Transform;
            }
        }
        scene.Free();
        var body = _parts["Body"].GetAabb();
        Fit = Fitted(type, builders, body, _parts["Roof"].GetAabb(), markers);
        Places = new(markers, Fit);
        var below = Fit * body;
        Ground = new Rect2(below.Position.X, below.Position.Z, below.Size.X, below.Size.Z);
        var roof = Fit * _parts["Roof"].GetAabb();
        Height = roof.End.Y;
        Room = new Rect2(roof.Position.X, roof.Position.Z, roof.Size.X, roof.Size.Z).Grow(-Eave);
        Stock = new(Places, Ground, builders);
    }

    /// <summary>The name of the file, such as "egypt/house".</summary>
    public string Name { get; }

    /// <summary>From the model to its site.</summary>
    public Transform3D Fit { get; }

    /// <summary>The size and the place of a model on its site.</summary>
    /// <param name="type">The type of the building.</param>
    /// <param name="builders">Who built it. Their site can have another size.</param>
    /// <param name="body">The box of the walls and the things around them.</param>
    /// <param name="roof">The box of the roof. It counts too, else it goes into the roof of a neighbor.</param>
    /// <param name="markers">
    /// The markers of the model. `Corner1` and `Corner2` are two opposite corners of the site, for a model that needs a
    /// free strip beside its walls. Without them, the model fills the site.
    /// </param>
    public static Transform3D Fitted(BuildingType type, Civilization builders, Aabb body, Aabb roof, IReadOnlyDictionary<string, Transform3D> markers)
    {
        var kind = BuildingKinds.Of(type, builders);
        var whole = body.Merge(roof);
        var (width, depth) = (kind.Width * SimLand.CellSize / 1000f, kind.Depth * SimLand.CellSize / 1000f);
        var hasCorners = markers.TryGetValue("Corner1", out var one) & markers.TryGetValue("Corner2", out var two);
        var size = hasCorners
            ? width / Mathf.Abs(two.Origin.X - one.Origin.X)
            : Mathf.Clamp(Mathf.Min(width / whole.Size.X, depth / whole.Size.Z), Smallest, Largest);
        var middle = hasCorners ? (one.Origin + two.Origin) / 2 : whole.GetCenter();

        // The middle of the model goes to the middle of the site.
        return new(Basis.FromScale(Vector3.One * size), new Vector3(-middle.X, 0, -middle.Z) * size);
    }

    /// <summary>The markers of the model on its site.</summary>
    public ModelPlaces Places { get; }

    /// <summary>Where its goods lie.</summary>
    public StockPlaces Stock { get; }

    /// <summary>The ground that the building covers, around the middle of the site. Y is south.</summary>
    public Rect2 Ground { get; }

    public float Height { get; }

    /// <summary>The ground under the roof, without the edge that hangs over the walls. Y is south.</summary>
    public Rect2 Room { get; }

    public static BuildingModel Of(BuildingType type, Civilization builders) =>
        Known.TryGetValue((type, builders), out var model) ? model : Known[(type, builders)] = new(type, builders);

    /// <summary>The part, or null when the model has none. A well has no interior.</summary>
    public Mesh? Part(string name) => _parts.GetValueOrDefault(name);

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
    public Transform3D Work(int number) => Places[$"Work{(number % Math.Max(1, Places.Count("Work"))) + 1}"];

    /// <summary>The turn around the vertical axis for a side of the front: south, west, north or east.</summary>
    public static float Angle(int turn) => turn switch
    {
        1 => -Mathf.Pi / 2,
        2 => Mathf.Pi,
        3 => Mathf.Pi / 2,
        _ => 0,
    };
}
