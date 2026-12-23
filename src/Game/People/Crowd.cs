using System.Runtime.InteropServices;
using Godot;
using Terra.Game.World;
using Spin = System.Numerics.Quaternion;
using Vector3 = System.Numerics.Vector3;

namespace Terra.Game.People;

/// <summary>
/// Draws all the people. Give it the list of the people at each tick of the rules with <see cref="Show"/>. Between two
/// ticks it moves them, animates them and chooses the detail for the distance. It knows nothing about the rules.
/// </summary>
public sealed partial class Crowd : Node3D
{
    private const int Colors = 4;
    private const int Width = (Rig.FloatsForBones / 4) + Colors;
    private const float Reach = 9; // metres around the picture, because a shadow comes in from outside
    private const float Widest = 0.028f; // metres on each side of a far person
    private const float SmallestLoad = 9; // pixels of its person
    private const float SmallestTool = 20;
    private const float WideFrom = 48; // pixels
    private const float WideTo = 22;
    private const float EyeHeight = 1.58f; // of the model
    private const float AimSpeed = 4; // from the look of the player to the work, in parts of a second
    /// <summary>The arms before the eyes are this much farther than in life, in metres.</summary>
    public const float ArmsAhead = 0.26f;

    private static readonly Vector3 Arms = new(0, 0.26f, ArmsAhead);
    private static readonly Vector3 LoadedArms = new(0, 0.23f, 0.42f);
    private const int FarLevel = PeopleModels.Levels - 1;

    // A person this tall in pixels, or taller, gets the level.
    private static readonly float[] Pixels = [105, 34, 24];
    private readonly PeopleModels _models = new();
    private readonly Dictionary<int, Person> _byId = [];
    private readonly List<Person> _people = [];
    private readonly Batch[,] _bodies = new Batch[Enum.GetValues<Figure>().Length, PeopleModels.Levels];
    private readonly Batch[,] _changing = new Batch[Enum.GetValues<Figure>().Length, PeopleModels.Levels];

    // The sun draws each shadow up to four times, so a simple mesh makes it. Only a near person has a better one.
    private readonly Batch[] _nearShadows = new Batch[Enum.GetValues<Figure>().Length];
    private readonly Batch[] _shadows = new Batch[Enum.GetValues<Figure>().Length];
    private readonly Batch?[] _tools = new Batch?[Enum.GetValues<Tool>().Length];
    private readonly Batch?[] _loads = new Batch?[Enum.GetValues<Load>().Length];
    private readonly Batch?[] _farLoads = new Batch?[Enum.GetValues<Load>().Length];
    private readonly ShaderMaterial _skin = Material("people");
    private readonly ShaderMaterial _changingSkin = Material("changing_people");
    private readonly ShaderMaterial _thing = Material("thing");
    private float[] _rows = [];
    private Image? _image;
    private ImageTexture? _texture;
    private double _now;
    private readonly NearShadows _filter = new();
    private readonly Dictionary<Move, (Vector3 Edge, Vector3 Cut)> _hits = [];
    private double _passed;
    private float _aim;
    private double _step;
    private long _tick;

    /// <summary>The seconds of play between two ticks of the rules.</summary>
    public float TickSeconds { get; set; } = 0.1f;

    /// <summary>1 is the normal speed, 0 is a pause.</summary>
    public float Speed { get; set; } = 1;

    /// <summary>
    /// The number of the person at whose eyes the camera is, or 0. Only the arms and the things in the hands show, and
    /// they follow the look. The shadow is whole.
    /// </summary>
    public int AtEyes { get; set; }

    /// <summary>The camera is with one of the people, or on the way.</summary>
    public bool IsNear { get; set; }

    /// <summary>A foot of a person, by number, meets the ground at a place.</summary>
    public event Action<int, Godot.Vector3>? Stepped;

    public override void _Ready()
    {
        foreach (var figure in Enum.GetValues<Figure>())
        {
            for (var level = 0; level < PeopleModels.Levels; level++)
            {
                _bodies[(int)figure, level] = new Batch(this, _models.Figure(figure, level), _skin, GeometryInstance3D.ShadowCastingSetting.Off);
                _changing[(int)figure, level] = new Batch(this, _models.Figure(figure, level), _changingSkin, GeometryInstance3D.ShadowCastingSetting.Off);
            }
            _nearShadows[(int)figure] = new Batch(this, _models.Figure(figure, 2), _skin, GeometryInstance3D.ShadowCastingSetting.ShadowsOnly);
            _shadows[(int)figure] = new Batch(this, _models.Figure(figure, PeopleModels.Shadow), _skin, GeometryInstance3D.ShadowCastingSetting.ShadowsOnly);
        }
        foreach (var tool in Enum.GetValues<Tool>().Skip(1))
        {
            _tools[(int)tool] = new Batch(this, _models.Thing(tool.ToString()), _thing);
        }
        foreach (var load in Enum.GetValues<Load>().Skip(1))
        {
            _loads[(int)load] = new Batch(this, _models.Thing(load.ToString()), _thing);
            _farLoads[(int)load] = new Batch(this, _models.Thing(load.ToString()), _thing, GeometryInstance3D.ShadowCastingSetting.Off);
        }
        var one = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            UseCustomData = true,
            Mesh = _models.Figure(default, 0),
            InstanceCount = 1,
        };
        AddChild(new WarmUp(new MultiMeshInstance3D { Multimesh = one, MaterialOverride = _changingSkin }));
    }

    /// <summary>
    /// The edge of the tool at the hit of a stroke, and the way that it goes, for a body at zero that looks along Z. The
    /// arms before the eyes are higher and farther, see <see cref="AtEyes"/>.
    /// </summary>
    public (Vector3 Edge, Vector3 Cut) Hit(Move move, float height, bool isAtEyes)
    {
        if (!_hits.TryGetValue(move, out var hit))
        {
            // The head of each tool in art/people/bodies/tools.py.
            var head = move switch
            {
                Move.Chop => new Vector3(0, 0.255f, 0.158f),
                // The front of the head: the pick breaks a wall of rock, and its lower end is nearer to the body.
                Move.DigStone => new Vector3(0, 0.340f, 0.100f),
                _ => new Vector3(0, 0.200f, 0.073f),
            };
            var (pose, joints) = (new Pose(), new Joint[Bones.Count]);
            pose.Read(_models.Clip(move.ToString()), 0);
            _models.Rig.Solve(pose, joints, new float[Rig.FloatsForBones]);
            var tool = joints[Bones.Tool];
            _hits[move] = hit = (tool.Place + Vector3.Transform(head, tool.Turn), Vector3.Transform(Vector3.UnitZ, tool.Turn));
        }
        return ((hit.Edge + (isAtEyes ? Arms : Vector3.Zero)) * (height / Person.ModelHeight), hit.Cut);
    }

    /// <summary>The people at the newest tick. A person who is not in the list goes away.</summary>
    public void Show(IReadOnlyList<PersonView> people)
    {
        _tick++;

        // The part of the frame after the tick counts for the next one, or people would walk in jerks. It is never longer
        // than a frame. It is below zero when the frame of this tick is not counted yet.
        _passed = _tick == 1 ? 0 : Math.Clamp(_passed - TickSeconds, -_step, _step) * 0.95;
        foreach (var view in people)
        {
            if (_byId.TryGetValue(view.Id, out var person))
            {
                person.Next(view);
            }
            else
            {
                person = new Person(view, _models);
                _byId.Add(view.Id, person);
                _people.Add(person);
            }
            person.Seen = _tick;
        }
        for (var i = _people.Count - 1; i >= 0; i--)
        {
            if (_people[i].Seen != _tick)
            {
                _byId.Remove(_people[i].View.Id);
                _people[i] = _people[^1];
                _people.RemoveAt(_people.Count - 1);
            }
        }
    }

    /// <summary>The shadows of the clouds of the land. Without it, no cloud covers the people.</summary>
    public void UseClouds(Texture2D noise)
    {
        _skin.SetShaderParameter("noise_map", noise);
        _changingSkin.SetShaderParameter("noise_map", noise);
        _thing.SetShaderParameter("noise_map", noise);
    }

    public override void _Process(double delta)
    {
        if (_people.Count == 0)
        {
            _filter.Stop();
            Fill(); // The last person of the picture before must go away too.
            return;
        }
        if (GetViewport().GetCamera3D() is not { } camera)
        {
            return;
        }
        var step = (float)delta * Speed;
        _now += step;
        _passed += step;
        _step = step;
        var share = Math.Clamp((float)_passed / TickSeconds, 0, 1);
        MakeRoom();
        var sight = new Sight(camera, GetViewport());
        var floats = Width * 4;
        Parallel.For(0, _people.Count, i =>
        {
            var person = _people[i];
            person.InArms = person.View.Id == AtEyes;
            person.Advance(share, step, TickSeconds, _now);
            person.Level.Follow(LevelOf(person, sight), (float)delta);
            if (person.Level.Now < 0)
            {
                return;
            }
            person.Shape();
            var row = _rows.AsSpan(i * floats, floats);
            _models.Rig.Solve(person.Pose, person.Joints, row);
            var look = person.View.Look;
            ReadOnlySpan<Color> colors = [look.Skin, look.Hair, look.Cloth, look.Trim];
            MemoryMarshal.Cast<Color, float>(colors).CopyTo(row[Rig.FloatsForBones..]);
        });
        foreach (var person in _people)
        {
            if (person.Steps)
            {
                Stepped?.Invoke(person.View.Id, new(person.Place.X, person.Place.Y, person.Place.Z));
            }
        }
        _image!.SetData(Width, _rows.Length / floats, false, Image.Format.Rgbaf, MemoryMarshal.AsBytes(_rows.AsSpan()));
        _texture!.Update(_image);
        _filter.Follow(_people.Max(person => person.Pixels), IsNear);
        Fill();
    }

    public override void _ExitTree() => _filter.Stop();

    private static ShaderMaterial Material(string name)
    {
        var material = new ShaderMaterial { Shader = GD.Load<Shader>($"res://People/{name}.gdshader") };
        var clear = Image.CreateEmpty(1, 1, false, Image.Format.Rgba8);
        material.SetShaderParameter("noise_map", ImageTexture.CreateFromImage(clear));
        return material;
    }

    private static int LevelOf(Person person, Sight sight)
    {
        var middle = person.Place + new Vector3(0, 0.9f, 0);
        person.Pixels = 0;
        if (!sight.Sees(middle, Reach))
        {
            return -1;
        }
        var tall = person.Pixels = sight.PixelsOf(middle, person.View.Look.Height);
        for (var level = 0; level < FarLevel; level++)
        {
            // A person near the border keeps the level, so that it does not change at each step of the camera.
            var border = Pixels[level] * (person.Level.Now == level ? 0.9f : 1);
            if (tall > border)
            {
                return level;
            }
        }
        return FarLevel;
    }

    /// <summary>The picture with one row for each person grows with the crowd.</summary>
    private void MakeRoom()
    {
        var rows = _rows.Length / (Width * 4);
        if (_people.Count <= rows)
        {
            return;
        }
        rows = Math.Max(64, Math.Max(_people.Count, rows * 2));
        _rows = new float[rows * Width * 4];
        _image = Image.CreateEmpty(Width, rows, false, Image.Format.Rgbaf);
        _texture = ImageTexture.CreateFromImage(_image);
        _skin.SetShaderParameter("bones", _texture);
        _changingSkin.SetShaderParameter("bones", _texture);
    }

    private void Fill()
    {
        var all = _bodies.Cast<Batch?>().Concat(_changing.Cast<Batch?>()).Concat(_nearShadows).Concat(_shadows).Concat(_tools).Concat(_loads).Concat(_farLoads).OfType<Batch>().ToList();
        all.ForEach(batch => batch.Clear());
        for (var i = 0; i < _people.Count; i++)
        {
            var person = _people[i];
            if (person.Level.Now < 0)
            {
                continue;
            }
            var look = person.View.Look;
            var turn = Spin.CreateFromAxisAngle(Vector3.UnitY, person.Turn);
            var size = new Vector3(look.Width, 1, look.Width) * person.Scale;

            // Nobody sees the change, because it grows slowly with the distance.
            var wider = Widest * Math.Clamp((WideFrom - person.Pixels) / (WideFrom - WideTo), 0, 1);
            var isAtEyes = person.View.Id == AtEyes;
            var (seen, seenTurn) = isAtEyes ? BeforeEyes(person) : (person.Place, turn);
            var kind = isAtEyes ? 2 : person.Sleeps ? 1 : 0;
            if (person.Level.Before < 0 || isAtEyes)
            {
                _bodies[(int)look.Figure, person.Level.Now].Add(seen, seenTurn, size, i, person.Bits, wider, kind);
            }
            else
            {
                // The shader reads which one comes and which one goes from the part after the point.
                var part = person.Level.Part * 0.2f;
                _changing[(int)look.Figure, person.Level.Now].Add(seen, seenTurn, size, i, person.Bits, wider, kind + 0.02f + part);
                _changing[(int)look.Figure, person.Level.Before].Add(seen, seenTurn, size, i, person.Bits, wider, kind + 0.26f + part);
            }
            if (person.Level.Now == 0)
            {
                _nearShadows[(int)look.Figure].Add(person.Place, turn, size, i, person.Bits, -0.012f);
            }
            else
            {
                _shadows[(int)look.Figure].Add(person.Place, turn, size, i, person.Bits);
            }
            if (person.Pixels > SmallestTool || isAtEyes)
            {
                AddTool(person, seen, seenTurn);
            }
            if (person.Pixels > SmallestLoad)
            {
                AddLoad(person, seen, seenTurn);
            }
        }
        all.ForEach(batch => batch.Send());
    }

    // The arms hang from the camera, a little higher and farther than in life. Else the player would never see them.
    private (Vector3 Place, Spin Turn) BeforeEyes(Person person)
    {
        var camera = GetViewport().GetCamera3D().GlobalTransform;
        var way = -camera.Basis.Z;
        var look = Spin.CreateFromAxisAngle(Vector3.UnitY, MathF.Atan2(way.X, way.Z))
            * Spin.CreateFromAxisAngle(Vector3.UnitX, -MathF.Asin(Math.Clamp(way.Y, -1, 1)));

        // The hands stay at the work before the body, also when the player looks to the side.
        var isWorking = person.View.IsAtWork;
        _aim = Math.Clamp(_aim + ((isWorking ? 1 : -1) * (float)_step * AimSpeed), 0, 1);
        var turn = Spin.Slerp(look, Spin.CreateFromAxisAngle(Vector3.UnitY, person.Turn), _aim * _aim * (3 - (2 * _aim)));
        var hang = person.View.Load == Load.None ? Arms : LoadedArms;
        var eye = new Vector3(camera.Origin.X, camera.Origin.Y, camera.Origin.Z);
        return (eye + Vector3.Transform((hang - new Vector3(0, EyeHeight, 0)) * person.Scale, turn), turn);
    }

    // A thing in the hands grows from nothing, so it does not jump out of the hand.
    private float Grown(Person person, float smallest) => person.View.Id == AtEyes ? 1 : Math.Clamp(((person.Pixels / smallest) - 1) * 3, 0, 1);

    private void AddTool(Person person, Vector3 place, Spin turn)
    {
        var view = person.View;
        var size = new Vector3(person.Scale * Grown(person, SmallestTool));
        var tool = view.Tool != Tool.None ? view.Tool : view.Move switch
        {
            Move.DrawWater => Tool.Rope,
            Move.Eat => Tool.Bread,
            _ => Tool.None,
        };
        if (_tools[(int)tool] is { } tools)
        {
            var joint = person.Joints[Bones.Tool];
            var way = turn * joint.Turn;
            tools.Add(place + Vector3.Transform(joint.Place * person.Scale, turn), tool == Tool.Bucket ? Hanging(way) : way, size);
        }
    }

    private void AddLoad(Person person, Vector3 place, Spin turn)
    {
        var view = person.View;
        if ((person.Level.Now < FarLevel ? _loads : _farLoads)[(int)view.Load] is { } loads)
        {
            var size = new Vector3(person.Scale * Grown(person, SmallestLoad));
            var joint = person.Joints[Bones.Load];
            var across = view.Load == Load.Amphora ? 0 : person.Across;
            var way = turn * joint.Turn * Spin.CreateFromAxisAngle(Vector3.UnitY, across * MathF.PI / 2);
            loads.Add(place + Vector3.Transform(joint.Place * person.Scale, turn), way, size);
        }
    }

    /// <summary>A bucket hangs straight down from the hand. Its bottom is at the front of the tool.</summary>
    private static Spin Hanging(Spin way)
    {
        var front = Vector3.Transform(Vector3.UnitZ, way);
        var down = Vector3.Normalize(Vector3.Lerp(front, -Vector3.UnitY, 0.85f));
        var axis = Vector3.Cross(front, down);
        var turn = new Spin(axis, 1 + Vector3.Dot(front, down));
        return turn.LengthSquared() < 1e-6f ? way : Spin.Normalize(turn) * way;
    }
}
