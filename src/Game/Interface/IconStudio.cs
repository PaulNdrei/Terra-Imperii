using Godot;
using Terra.Game.Buildings;
using Terra.Game.Water;
using Terra.Game.Goods;
using Terra.Play.Build;
using Terra.Game.People;
using Terra.Game.Shell;
using Terra.Game.Transport;
using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;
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
    private readonly ShaderMaterial _road;
    private readonly ShaderMaterial[] _canal = [];
    private readonly Queue<(int Id, Look Look, ImageTexture Photo)> _portraits = [];
    private ImageTexture? _sitting;
    private Image? _shadow;
    private int _waited;
    private SubViewport? _booth;
    private Crowd? _sitter;
    private Camera3D? _lens;

    public IconStudio()
    {
        _road = new ShaderMaterial();
    }

    public IconStudio(Paints paints)
    {
        _road = paints.Make("res://Buildings/road.gdshader");
        _road.SetShaderParameter("is_photo", true);
        _canal = [paints.Make("res://Water/bank.gdshader"), paints.Make("res://Water/canal_water.gdshader")];
        foreach (var material in _canal)
        {
            material.SetShaderParameter("is_photo", true);
        }
    }

    /// <summary>A building as the city makes it.</summary>
    public Texture2D Of(Design design) => Of(design.Type, design.People ?? CityLook.Civilization);

    /// <summary>A building of the world, with the look of the people who built it.</summary>
    public Texture2D Of(Building building) => Of(building.Type, building.Builders);

    private ImageTexture Of(BuildingType type, Civilization builders) => Photo(
        (type, builders),
        () => type switch { BuildingType.Road => Road(), BuildingType.Canal => CanalMesh.Photo(_canal), _ when BuildingKinds.Of(type, builders).Deck is not null => Bridge(ModelNames.Of(type, builders)), _ => House(BuildingModel.Of(type, builders)) },
        type is BuildingType.Road or BuildingType.Canal ? 0.75f : 0.6f);

    /// <summary>A good as the city makes it.</summary>
    public Texture2D Of(Good good) => Of(good, CityLook.Civilization);

    /// <summary>A good of a people. Two peoples with the same look share the photo.</summary>
    public Texture2D Of(Good good, Civilization people) => Of(GoodLooks.Of(good, people));

    private ImageTexture Of(GoodLook look) => Photo(look, () => HeapOf(look), look.Tilt);

    /// <summary>A hand cart with no load.</summary>
    public Texture2D OfCart() => Photo("cart", Cart, 0.45f);

    /// <summary>A person from the chest up.</summary>
    public Texture2D Of(int id, Look look)
    {
        if (_photos.TryGetValue(look, out var known))
        {
            return known;
        }

        // Each person needs a texture of their own, because the real picture takes its place later.
        var photo = ImageTexture.CreateFromImage(_shadow ??= Shadow());
        _portraits.Enqueue((id, look, photo));
        return _photos[look] = photo;
    }

    // The camera looks from the front and a little from the side, as a photo for a catalog.
    private ImageTexture Photo(object key, Func<Node3D> make, float tilt)
    {
        if (_photos.TryGetValue(key, out var known))
        {
            return known;
        }
        var room = Room();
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
            Environment = Air(),
        });
        AddChild(room);

        // The photo is empty until the card made the picture. Then it gets smaller copies too, for a small button.
        var photo = Empty();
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
            Develop(room, photo);
            room.QueueFree();
            _open.RemoveAt(i);
        }
        Portraits();
    }

    private static void Develop(SubViewport room, ImageTexture photo)
    {
        // With no screen, as in the install test, the card makes no picture.
        if (DisplayServer.GetName() == "headless")
        {
            return;
        }
        var image = room.GetTexture().GetImage();
        image.Convert(Image.Format.Rgba8);
        image.GenerateMipmaps();
        photo.SetImage(image);
    }

    private static ImageTexture Empty() => ImageTexture.CreateFromImage(Image.CreateEmpty(Pixels, Pixels, true, Image.Format.Rgba8));

    // The soft form of a person, until the real picture comes. Many people need some moments, and an empty box looks broken.
    private static Image Shadow()
    {
        var image = Image.CreateEmpty(Pixels, Pixels, true, Image.Format.Rgba8);
        for (var y = 0; y < Pixels; y++)
        {
            for (var x = 0; x < Pixels; x++)
            {
                var at = new Vector2(x - (Pixels / 2f), y);
                var head = at.DistanceTo(new(0, Pixels * 0.40f)) - (Pixels * 0.15f);
                var body = (new Vector2(at.X, (at.Y - Pixels) * 0.9f).Length()) - (Pixels * 0.34f);
                image.SetPixel(x, y, new Color(Style.SoftInk, 0.25f * Mathf.Clamp(0.5f - Mathf.Min(head, body), 0, 1)));
            }
        }
        image.GenerateMipmaps();
        return image;
    }

    private static SubViewport Room()
    {
        var room = new SubViewport
        {
            Size = new(Pixels, Pixels),
            OwnWorld3D = true,
            TransparentBg = true,
            Msaa3D = Viewport.Msaa.Msaa4X,
            RenderTargetUpdateMode = SubViewport.UpdateMode.Once,
        };
        room.AddChild(new DirectionalLight3D { RotationDegrees = new(-42, -14, 0), LightColor = new Color(1, 0.93f, 0.8f), LightEnergy = 1.35f, ShadowEnabled = true });
        return room;
    }

    private static Godot.Environment Air() => new()
    {
        BackgroundMode = Godot.Environment.BGMode.Color,
        BackgroundColor = new Color(0, 0, 0, 0),
        AmbientLightSource = Godot.Environment.AmbientSource.Color,
        AmbientLightColor = new Color(0.80f, 0.82f, 0.95f),
        AmbientLightEnergy = 0.62f,
    };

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

    private Node3D Cart()
    {
        var node = new Node3D();
        node.AddChild(new MeshInstance3D { Mesh = CartMesh.Body(), MaterialOverride = _paint });
        foreach (var side in (float[])[-1, 1])
        {
            node.AddChild(new MeshInstance3D { Mesh = CartMesh.Wheel(), MaterialOverride = _paint, Position = new(side * CartPose.Track, CartMesh.Radius, 0) });
        }
        return node;
    }

    private Node3D Bridge(string model)
    {
        var node = new Node3D();
        node.AddChild(new MeshInstance3D { Mesh = DeckMeshes.Photo(DeckPieces.Of(model)), MaterialOverride = _paint });
        return node;
    }

    private Node3D HeapOf(GoodLook look)
    {
        var node = new Node3D();
        if (look.Photo is { } photo)
        {
            node.AddChild(new MeshInstance3D { Mesh = GoodLook.Built(photo), MaterialOverride = _paint });
            return node;
        }
        var isLogs = look.Heap == Heap.Logs;
        foreach (var place in Stacks.Of(look, isLogs ? 3 : look.Units, 5, isLogs ? new(2, 1, 2) : new(1, 1, 1)))
        {
            // One log would be a thin line, so the picture shows a short one.
            var squeeze = isLogs ? new Vector3(0.55f, 1, 1) : Vector3.One;
            node.AddChild(new MeshInstance3D { Mesh = look.Mesh, MaterialOverride = _paint, Transform = place.Place.Scaled(squeeze) });
        }
        return node;
    }

    // One room takes all the portraits, one after the other, because each crowd reads all the models of the people.
    private void Portraits()
    {
        if (_sitting is { } now)
        {
            if (++_waited < 4)
            {
                return;
            }
            Develop(_booth!, now);
            _sitting = null;
        }
        if (_portraits.Count == 0)
        {
            if (_booth is not null)
            {
                _booth.RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled;
            }
            return;
        }
        if (_booth is null)
        {
            _booth = Room();
            _booth.AddChild(_sitter = new Crowd());
            _booth.AddChild(_lens = new Camera3D { Fov = 14, Near = 0.5f, Far = 20, Environment = Air() });
            AddChild(_booth);
        }
        _booth.RenderTargetUpdateMode = SubViewport.UpdateMode.Always;
        var (id, look, photo) = _portraits.Dequeue();
        var eye = look.Height * 0.86f;
        _lens!.LookAtFromPosition(new(1.1f, eye + 0.12f, 2.9f), new(0, eye, 0));
        _sitter!.Show([new PersonView(id, Vector3.Zero, 0.1f, look, Move.Idle)]);
        (_sitting, _waited) = (photo, 0);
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
