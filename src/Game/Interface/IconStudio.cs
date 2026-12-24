using Godot;
using Terra.Game.Buildings;
using Terra.Game.Water;
using Terra.Game.Goods;
using Terra.Game.People;
using Terra.Game.Shell;
using Terra.Play.Pictures;
using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;
using Terra.Sim.Goods;

namespace Terra.Game.Interface;

/// <summary>
/// Takes a small photo of each building, good and person, so the pictures of the buttons are always the same as the
/// things of the world. A button gets its picture at once: first a quiet gray sign, and later the photo in its place.
/// One photo after another keeps the game fluid, and most of them are ready before the player opens a menu.
/// </summary>
internal sealed partial class IconStudio : Node
{
    /// <summary>The photos of so many people begin at the start. Later people wait for the player.</summary>
    private const int FirstPeople = 12;

    private readonly Dictionary<object, ImageTexture> _photos = [];
    private readonly Dictionary<object, PhotoJob> _waiting = [];
    private readonly PhotoOrder<object> _queue = new();
    private readonly StandardMaterial3D _paint = new() { VertexColorUseAsAlbedo = true, VertexColorIsSrgb = true, Roughness = 1 };
    private readonly ShaderMaterial _road = new();
    private readonly ShaderMaterial[] _canal = [];
    private readonly ThingRoom _things = new();
    private readonly PersonRoom? _people;
    private PhotoJob? _open;
    private int _waited;

    public IconStudio()
    {
    }

    public IconStudio(Paints paints, PeopleModels models)
    {
        _road = paints.Make("res://Buildings/road.gdshader");
        _road.SetShaderParameter("is_photo", true);
        _canal = [paints.Make("res://Water/bank.gdshader"), paints.Make("res://Water/canal_water.gdshader")];
        foreach (var material in _canal)
        {
            material.SetShaderParameter("is_photo", true);
        }
        _people = new PersonRoom(models);
    }

    public override void _Ready()
    {
        AddChild(_things);
        AddChild(_people);
    }

    /// <summary>A building as the city makes it.</summary>
    public Texture2D Of(Design design) => Of(design.Type, design.People ?? CityLook.Civilization);

    /// <summary>A building of the world, with the look of the people who built it.</summary>
    public Texture2D Of(Building building) => Of(building.Type, building.Builders);

    /// <summary>A good as the city makes it.</summary>
    public Texture2D Of(Good good) => Of(good, CityLook.Civilization);

    /// <summary>A good of a people. Two peoples with the same look share the photo.</summary>
    public Texture2D Of(Good good, Civilization people)
    {
        var look = GoodLooks.Of(good, people);
        return Photo(look, SignShape.Good, _things, () => true, () => _things.Sit(HeapOf(look), look.Tilt));
    }

    /// <summary>A person from the chest up.</summary>
    public Texture2D Of(int id, Look look) => Photo(look, SignShape.Person, _people!, () => true, () => _people!.Sit(id, look));

    /// <summary>The player can open a menu with these buildings soon, so their photos come when nobody waits for another one.</summary>
    public void Prepare(IEnumerable<Design> designs)
    {
        foreach (var design in designs)
        {
            Photo(design.Type, design.People ?? CityLook.Civilization, isAsked: false);
        }
    }

    /// <summary>The same for the first people of the city.</summary>
    public void Prepare(IEnumerable<(int Id, Look Look)> people)
    {
        foreach (var (id, look) in people.Take(FirstPeople))
        {
            Photo(look, SignShape.Person, _people!, () => true, () => _people!.Sit(id, look), isAsked: false);
        }
    }

    private ImageTexture Of(BuildingType type, Civilization builders) => Photo(type, builders, isAsked: true);

    private ImageTexture Photo(BuildingType type, Civilization builders, bool isAsked) => type switch
    {
        BuildingType.Road => Photo((type, builders), SignShape.Ground, _things, () => true, () => _things.Sit(Road(), 0.75f), isAsked),
        BuildingType.Canal => Photo((type, builders), SignShape.Ground, _things, () => true, () => _things.Sit(CanalMesh.Photo(_canal), 0.75f), isAsked),
        _ => Photo((type, builders), SignShape.Building, _things, () => BuildingModel.IsReady(type, builders), () => _things.Sit(House(BuildingModel.Of(type, builders)), 0.6f), isAsked),
    };

    private ImageTexture Photo(object key, SignShape sign, PhotoRoom room, Func<bool> isReady, Action sit, bool isAsked = true)
    {
        if (!_photos.TryGetValue(key, out var photo))
        {
            // Each one needs a texture of its own, because the real picture takes its place later.
            _photos[key] = photo = ImageTexture.CreateFromImage(PhotoSign.Of(sign));
            _waiting[key] = new(photo, room, isReady, sit);
        }
        if (_waiting.ContainsKey(key))
        {
            _queue.Ask(key, isAsked ? (long)Engine.GetProcessFrames() : PhotoOrder<object>.Never);
        }
        return photo;
    }

    public override void _Process(double delta)
    {
        if (_open is { } open)
        {
            if (++_waited < open.Room.Frames)
            {
                return;
            }
            open.Room.Develop(open.Photo);
            _open = null;
        }
        if (!_queue.TryPeek(out var key))
        {
            _things.Rest();
            _people?.Rest();
            return;
        }
        var next = _waiting[key];
        if (!next.IsReady())
        {
            return;
        }
        _queue.Take(key);
        _waiting.Remove(key);
        next.Sit();
        (_open, _waited) = (next, 0);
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

/// <summary>A photo that waits for its turn.</summary>
/// <param name="Photo">The picture of the buttons. It shows the gray sign until then.</param>
/// <param name="Room">Where the photo happens.</param>
/// <param name="IsReady">False while the model comes from the disk. The first call starts that.</param>
/// <param name="Sit">Puts the thing before the camera.</param>
internal sealed record PhotoJob(ImageTexture Photo, PhotoRoom Room, Func<bool> IsReady, Action Sit);
