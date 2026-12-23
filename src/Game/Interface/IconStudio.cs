using Godot;
using Terra.Game.Buildings;
using Terra.Game.Goods;
using Terra.Game.Play.Crowd;
using Terra.Sim.Buildings;
using Terra.Sim.Goods;

namespace Terra.Game.Interface;

/// <summary>
/// Takes a small photo of each building, good and person at the start. So the pictures of the buttons are always the
/// same as the things of the world.
/// </summary>
internal sealed partial class IconStudio : Node
{
    private const int Pixels = 192;
    private readonly Dictionary<object, ImageTexture> _photos = [];
    private readonly List<(SubViewport Room, ImageTexture Photo, int Frame)> _open = [];
    private readonly StandardMaterial3D _paint = new() { VertexColorUseAsAlbedo = true, VertexColorIsSrgb = true, Roughness = 1 };
    private readonly ShaderMaterial _people;
    private readonly ShaderMaterial _road;

    public IconStudio()
    {
        _people = new ShaderMaterial();
        _road = new ShaderMaterial();
    }

    public IconStudio(Paints paints) => (_people, _road) = (paints.Make("res://Play/Crowd/simple_person.gdshader"), paints.Make("res://Buildings/road.gdshader"));

    public Texture2D Of(BuildingType type) => Photo(type, () => type == BuildingType.Road ? Road() : House(BuildingModel.Of(type)), type == BuildingType.Road ? 0.75f : 0.6f);

    public Texture2D Of(Good good) => Photo(good, () => Heap(good), good is Good.Water ? 0.2f : 0.55f);

    /// <summary>A person from the chest up.</summary>
    public Texture2D Of(Look look) => Photo((look.IsWoman, look.IsChild, look.Seed), () => Person(look), 0.06f);

    // The camera looks from the front and a little from the side, as a photo for a catalog.
    private ImageTexture Photo(object key, Func<Node3D> make, float tilt)
    {
        if (_photos.TryGetValue(key, out var known))
        {
            return known;
        }
        var room = new SubViewport
        {
            Size = new(Pixels, Pixels),
            OwnWorld3D = true,
            TransparentBg = true,
            Msaa3D = Viewport.Msaa.Msaa4X,
            RenderTargetUpdateMode = SubViewport.UpdateMode.Once,
        };
        var thing = make();
        room.AddChild(thing);
        var box = Bounds(thing);
        var turn = new Basis(Vector3.Up, 0.6f) * new Basis(Vector3.Right, -tilt);
        var size = Fit(box, turn);
        room.AddChild(new Camera3D
        {
            Projection = Camera3D.ProjectionType.Orthogonal,
            Size = size.Length * 1.05f,
            Transform = new(turn, (turn * new Vector3(size.Middle.X, size.Middle.Y, 0)) + (turn.Z * 60)),
            Near = 1,
            Far = 140,
            Environment = new Godot.Environment
            {
                BackgroundMode = Godot.Environment.BGMode.Color,
                BackgroundColor = new Color(0, 0, 0, 0),
                AmbientLightSource = Godot.Environment.AmbientSource.Color,
                AmbientLightColor = new Color(0.80f, 0.82f, 0.95f),
                AmbientLightEnergy = 0.62f,
            },
        });
        room.AddChild(new DirectionalLight3D { RotationDegrees = new(-42, -14, 0), LightColor = new Color(1, 0.93f, 0.8f), LightEnergy = 1.35f, ShadowEnabled = true });
        AddChild(room);

        // The photo is empty until the card made the picture. Then it gets smaller copies too, for a small button.
        var photo = ImageTexture.CreateFromImage(Image.CreateEmpty(Pixels, Pixels, true, Image.Format.Rgba8));
        _open.Add((room, photo, 0));
        return _photos[key] = photo;
    }

    public override void _Process(double delta)
    {
        for (var i = _open.Count - 1; i >= 0; i--)
        {
            var (room, photo, frame) = _open[i];
            if (frame < 3)
            {
                _open[i] = (room, photo, frame + 1);
                continue;
            }
            var image = room.GetTexture().GetImage();
            image.Convert(Image.Format.Rgba8);
            image.GenerateMipmaps();
            photo.SetImage(image);
            room.QueueFree();
            _open.RemoveAt(i);
        }
    }

    private static (Vector2 Middle, float Length) Fit(Aabb box, Basis turn)
    {
        var (low, high) = (new Vector2(float.MaxValue, float.MaxValue), new Vector2(float.MinValue, float.MinValue));
        for (var i = 0; i < 8; i++)
        {
            var point = turn.Inverse() * box.GetEndpoint(i);
            low = low.Min(new Vector2(point.X, point.Y));
            high = high.Max(new Vector2(point.X, point.Y));
        }
        var size = high - low;
        return ((low + high) / 2, Mathf.Max(size.X, size.Y));
    }

    private static Aabb Bounds(Node3D thing)
    {
        Aabb? all = null;
        foreach (var part in thing.GetChildren().OfType<MeshInstance3D>())
        {
            var box = part.Transform * part.GetAabb();
            all = all?.Merge(box) ?? box;
        }
        return thing.Transform * (all ?? new Aabb());
    }

    private Node3D House(BuildingModel model)
    {
        var node = new Node3D();
        foreach (var part in (string[])["Body", "Roof"])
        {
            node.AddChild(new MeshInstance3D { Mesh = model.Part(part), MaterialOverride = _paint });
        }
        return node;
    }

    private Node3D Heap(Good good)
    {
        var node = new Node3D();
        var count = good switch { Good.Wood => 3, Good.Stone => 1, _ => 1 };
        foreach (var place in Stacks.Of(good, count * GoodMeshes.Units(good), 5, good == Good.Wood ? 2 : 1))
        {
            // One log would be a thin line, so the picture shows a short one.
            var squeeze = good == Good.Wood ? new Vector3(0.55f, 1, 1) : Vector3.One;
            node.AddChild(new MeshInstance3D { Mesh = GoodMeshes.Of(good), MaterialOverride = _paint, Transform = place.Scaled(squeeze) });
        }
        return node;
    }

    private Node3D Person(Look look)
    {
        var node = new Node3D();
        var many = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = PersonMeshes.Person(look.IsWoman), InstanceCount = 1 };
        many.SetInstanceTransform(0, Transform3D.Identity);
        many.SetInstanceCustomData(0, new Color(0, 0, look.Seed * 0.6180339f % 1, 0));
        node.AddChild(new MultiMeshInstance3D { Multimesh = many, MaterialOverride = _people });

        // Only the head and the shoulders decide the size of the photo.
        node.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new(0.46f, 0.56f, 0.2f) }, Position = new(0, 1.52f, 0), Transparency = 1, Layers = 1 << 10 });
        return node;
    }

    private Node3D Road()
    {
        const int side = 24;
        var (points, normals, colors, faces) = (new List<Vector3>(), new List<Vector3>(), new List<Color>(), new List<int>());
        for (var row = 0; row <= side; row++)
        {
            for (var column = 0; column <= side; column++)
            {
                var (x, z) = (((float)column / side * 4) - 2, ((float)row / side * 4) - 2);
                points.Add(new(x, 0, z));
                normals.Add(Vector3.Up);
                colors.Add(new Color(1, 1, 1, Mathf.Clamp(1.15f - (Mathf.Abs(x + (Mathf.Sin(z) * 0.35f)) * 0.75f), 0, 1)));
                if (row < side && column < side)
                {
                    var at = (row * (side + 1)) + column;
                    faces.AddRange([at, at + 1, at + side + 1, at + 1, at + side + 2, at + side + 1]);
                }
            }
        }
        var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = points.ToArray();
        arrays[(int)Mesh.ArrayType.Normal] = normals.ToArray();
        arrays[(int)Mesh.ArrayType.Color] = colors.ToArray();
        arrays[(int)Mesh.ArrayType.Index] = faces.ToArray();
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        var node = new Node3D();
        node.AddChild(new MeshInstance3D { Mesh = mesh, MaterialOverride = _road });
        return node;
    }
}
