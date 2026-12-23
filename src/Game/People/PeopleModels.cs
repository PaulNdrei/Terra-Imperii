using System.Text.Json;
using Godot;
using Godot.Collections;
using Array = Godot.Collections.Array;
using Quaternion = System.Numerics.Quaternion;
using Vector3 = System.Numerics.Vector3;

namespace Terra.Game.People;

/// <summary>Reads the files of the people and the tools, and prepares them for the crowd.</summary>
internal sealed class PeopleModels
{
    public const int Levels = 4;

    /// <summary>The mesh that only makes the shadow.</summary>
    public const int Shadow = 4;

    // What a helmet hides, and what has no place over armor.
    private const Wear Hair = Wear.Cropped | Wear.Curly | Wear.Bald | Wear.Bun | Wear.HighBun | Wear.Braid | Wear.Pigtails | Wear.Bob | Wear.Hat | Wear.Veil;
    private const Wear Wide = Wear.Apron | Wear.Shawl | Wear.Drape;

    private const float FramesPerSecond = 30;
    private static readonly string[] Limbs = ["Shoulder", "UpperArm", "LowerArm", "Hand", "Fingers", "Thigh", "Shin", "Foot", "Toes"];
    private readonly Mesh[,] _figures = new Mesh[Enum.GetValues<Figure>().Length, Levels + 1];
    private readonly System.Collections.Generic.Dictionary<string, Clip> _clips = [];
    private readonly System.Collections.Generic.Dictionary<Figure, Wear[]> _options = [];
    private readonly System.Collections.Generic.Dictionary<Figure, Wear[]> _pieces = [];
    private readonly System.Collections.Generic.Dictionary<Figure, Mesh[]> _armor = [];
    private readonly System.Collections.Generic.Dictionary<string, Mesh> _things = [];
    private readonly Clip[,] _moves;

    public PeopleModels()
    {
        var scene = GD.Load<PackedScene>("res://People/Models/people.glb").Instantiate();
        var skeleton = Find<Skeleton3D>(scene);
        var (order, parents, rests) = ReadBones(skeleton);
        Rig = new Rig(parents, rests);
        var facts = Facts(scene);
        ReadOptions(facts["options"], _options);
        ReadOptions(facts["armor"], _pieces);
        foreach (var figure in Enum.GetValues<Figure>())
        {
            for (var level = 0; level <= Shadow; level++)
            {
                var name = $"{figure}{level}";
                var node = Find<MeshInstance3D>(scene, name);
                _figures[(int)figure, level] = ForShader(node.Mesh, BindsOf(node.Skin, skeleton, order));
            }
        }
        foreach (var figure in _pieces.Keys)
        {
            _armor[figure] = [.. Enumerable.Range(0, Levels).Select(level => Find<MeshInstance3D>(scene, $"{figure}Armor{level}")).Select(node => ForShader(node.Mesh, BindsOf(node.Skin, skeleton, order)))];
        }
        ReadClips(Find<AnimationPlayer>(scene), skeleton, order, JsonDocument.Parse(facts["clips"].AsString()).RootElement);
        scene.Free();
        _moves = MovesOf(_clips);
        var tools = GD.Load<PackedScene>("res://People/Models/tools.glb").Instantiate();
        foreach (var node in tools.FindChildren("*", nameof(MeshInstance3D), true, false).Cast<MeshInstance3D>())
        {
            _things[node.Name] = node.Mesh;
        }
        tools.Free();
    }

    public Rig Rig { get; }

    public Clip Clip(string name) => _clips[name];

    /// <summary>The movement with the arms for the things in the hands.</summary>
    public Clip Clip(Move move, Tool tool, LeftHand left) => _moves[(int)move, left == LeftHand.Bow ? 2 : tool == Tool.Spear ? 1 : 0];

    public IEnumerable<Figure> Armored => _armor.Keys;

    public Mesh Armor(Figure figure, int level) => _armor[figure][level];

    public Mesh Figure(Figure figure, int level) => _figures[(int)figure, level];

    public Mesh Thing(string name) => _things[name];

    /// <summary>The options of a look, as the bits that the shader reads.</summary>
    public int Bits(Look look)
    {
        var wear = look.Wear;
        if (ArmorBits(look) != 0)
        {
            wear &= ~Wide;
            wear &= (wear & Wear.Helmet) != 0 ? ~Hair : ~Wear.None;
        }
        return BitsOf(wear, _options[look.Figure]);
    }

    /// <summary>The same for the armor, or 0 when a person has none.</summary>
    public int ArmorBits(Look look) => _pieces.TryGetValue(look.Figure, out var pieces) ? BitsOf(look.Wear, pieces) : 0;

    private static int BitsOf(Wear wear, Wear[] options)
    {
        var bits = 0;
        for (var i = 0; i < options.Length; i++)
        {
            bits |= (wear & options[i]) != 0 ? 1 << i : 0;
        }
        return bits;
    }

    private static void ReadOptions(Variant text, System.Collections.Generic.Dictionary<Figure, Wear[]> into)
    {
        foreach (var (figure, names) in JsonSerializer.Deserialize<System.Collections.Generic.Dictionary<string, string[]>>(text.AsString())!)
        {
            into[Enum.Parse<Figure>(figure)] = [.. names.Select(Enum.Parse<Wear>)];
        }
    }

    // The file has a name such as `CutRightSpear` only where a spear or a bow needs other arms.
    private static Clip[,] MovesOf(System.Collections.Generic.Dictionary<string, Clip> clips)
    {
        string[] weapons = [string.Empty, "Spear", "Bow"];
        var result = new Clip[Enum.GetValues<Move>().Length, weapons.Length];
        foreach (var move in Enum.GetValues<Move>())
        {
            for (var i = 0; i < weapons.Length; i++)
            {
                result[(int)move, i] = clips.TryGetValue(move + weapons[i], out var clip) ? clip : clips[move.ToString()];
            }
        }
        return result;
    }

    private static T Find<T>(Node scene, string name = "*")
        where T : Node =>
        (T)scene.FindChildren(name, typeof(T).Name, true, false).First();

    /// <summary>The numbers that the art script left in the file.</summary>
    private static Dictionary Facts(Node node)
    {
        foreach (var one in node.FindChildren("*", string.Empty, true, false).Prepend(node))
        {
            if (one.HasMeta("extras") && one.GetMeta("extras").AsGodotDictionary() is { } facts && facts.ContainsKey("clips"))
            {
                return facts;
            }
        }
        throw new InvalidDataException("people.glb does not say what its clips are. Run `bun run people`.");
    }

    /// <summary>`order` gives the number of our bone for each bone of the engine.</summary>
    private static (int[] Order, int[] Parents, Vector3[] Rests) ReadBones(Skeleton3D skeleton)
    {
        string[] names =
        [
            "Hips", "Spine", "Chest", "Neck", "Head",
            .. Limbs.Select(bone => bone + "L"),
            .. Limbs.Select(bone => bone + "R"),
            "Tool", "Load",
        ];
        var numbers = names.Select(skeleton.FindBone).ToArray();
        if (numbers.Contains(-1) || names.Length != Bones.Count)
        {
            throw new InvalidDataException("The skeleton of people.glb is not the one of the game.");
        }
        var order = new int[skeleton.GetBoneCount()];
        System.Array.Fill(order, -1);
        for (var i = 0; i < numbers.Length; i++)
        {
            order[numbers[i]] = i;
        }
        return (
            order,
            [.. numbers.Select(number => skeleton.GetBoneParent(number) is var parent and >= 0 ? order[parent] : -1)],
            [.. numbers.Select(number => Plain(skeleton.GetBoneGlobalRest(number).Origin))]);
    }

    private static int[] BindsOf(Skin skin, Skeleton3D skeleton, int[] order)
    {
        var binds = new int[skin.GetBindCount()];
        for (var i = 0; i < binds.Length; i++)
        {
            var bone = skin.GetBindBone(i);
            binds[i] = order[bone >= 0 ? bone : skeleton.FindBone(skin.GetBindName(i))];
        }
        return binds;
    }

    /// <summary>The same mesh, but each corner holds its bones in CUSTOM0: the number, and the weight as its fraction.</summary>
    private static ArrayMesh ForShader(Mesh mesh, int[] binds)
    {
        var from = mesh.SurfaceGetArrays(0);
        var (bones, weights) = (from[(int)Mesh.ArrayType.Bones].AsInt32Array(), from[(int)Mesh.ArrayType.Weights].AsFloat32Array());
        var count = from[(int)Mesh.ArrayType.Vertex].AsVector3Array().Length;
        var each = bones.Length / count;
        var packed = new float[count * 4];
        for (var corner = 0; corner < count; corner++)
        {
            for (var i = 0; i < 4; i++)
            {
                var weight = weights[(corner * each) + i];
                packed[(corner * 4) + i] = weight > 0 ? binds[bones[(corner * each) + i]] + (Math.Min(weight, 1) * 0.999f) : 0;
            }
        }
        var into = new Array();
        into.Resize((int)Mesh.ArrayType.Max);
        foreach (var part in new[] { Mesh.ArrayType.Vertex, Mesh.ArrayType.Normal, Mesh.ArrayType.Color, Mesh.ArrayType.TexUV, Mesh.ArrayType.Index })
        {
            into[(int)part] = from[(int)part];
        }
        into[(int)Mesh.ArrayType.Custom0] = packed;
        var result = new ArrayMesh();
        result.AddSurfaceFromArrays(
            Mesh.PrimitiveType.Triangles,
            into,
            flags: (Mesh.ArrayFormat)((long)Mesh.ArrayCustomFormat.RgbaFloat << (int)Mesh.ArrayFormat.FormatCustom0Shift));
        return result;
    }

    private void ReadClips(AnimationPlayer player, Skeleton3D skeleton, int[] order, JsonElement facts)
    {
        foreach (var fact in facts.EnumerateObject())
        {
            var animation = player.GetAnimation(fact.Name);
            var frames = Mathf.RoundToInt(animation.Length * FramesPerSecond) + 1;
            var fights = fact.Value.TryGetProperty("grip", out var grip);
            float Share(string name) => fact.Value.TryGetProperty(name, out var share) ? share.GetSingle() : 2;
            var clip = new Clip(fact.Name, (float)animation.Length, fact.Value.GetProperty("loop").GetBoolean(), fact.Value.GetProperty("stride").GetSingle(), frames)
            {
                Fights = fights,
                Grip = fights ? (grip[0].GetSingle(), grip[1].GetSingle()) : default,
                Arrow = Share("arrow"),
                String = Share("string"),
            };
            for (var frame = 0; frame < frames; frame++)
            {
                ReadFrame(animation, skeleton, order, clip, frame);
            }
            _clips[fact.Name] = clip;
        }
    }

    // The file has the turns of the engine. The rig wants the difference with the rest pose, in the space of the body.
    private static void ReadFrame(Animation animation, Skeleton3D skeleton, int[] order, Clip clip, int frame)
    {
        var time = Math.Min(frame / FramesPerSecond, animation.Length);
        var poses = Enumerable.Range(0, skeleton.GetBoneCount()).Select(skeleton.GetBoneRest).ToArray();
        for (var track = 0; track < animation.GetTrackCount(); track++)
        {
            var bone = skeleton.FindBone(animation.TrackGetPath(track).GetConcatenatedSubNames());
            if (animation.TrackGetType(track) == Animation.TrackType.Rotation3D)
            {
                poses[bone].Basis = new Basis(animation.RotationTrackInterpolate(track, time));
            }
            else if (animation.TrackGetType(track) == Animation.TrackType.Position3D)
            {
                poses[bone].Origin = animation.PositionTrackInterpolate(track, time);
            }
        }

        // The engine lists a parent before its children.
        var turns = new Godot.Quaternion[poses.Length];
        for (var bone = 0; bone < poses.Length; bone++)
        {
            var parent = skeleton.GetBoneParent(bone);
            if (parent >= 0)
            {
                poses[bone] = poses[parent] * poses[bone];
            }
            turns[bone] = (poses[bone].Basis.GetRotationQuaternion() * skeleton.GetBoneGlobalRest(bone).Basis.GetRotationQuaternion().Inverse()).Normalized();
            if (order[bone] < 0)
            {
                continue;
            }
            var above = parent < 0 ? Godot.Quaternion.Identity : turns[parent].Inverse();
            var own = (above * turns[bone]).Normalized();
            clip.Turns[(frame * Bones.Count) + order[bone]] = new Quaternion(own.X, own.Y, own.Z, own.W);
            var movable = System.Array.IndexOf(Bones.Movable, order[bone]);
            if (movable >= 0)
            {
                var from = parent < 0 ? Godot.Vector3.Zero : poses[parent].Origin;
                clip.Places[(frame * Bones.Movable.Length) + movable] = Plain(above * (poses[bone].Origin - from));
            }
        }
    }

    private static Vector3 Plain(Godot.Vector3 v) => new(v.X, v.Y, v.Z);
}
