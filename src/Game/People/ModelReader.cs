using System.Text.Json;
using Godot;
using Godot.Collections;
using Array = Godot.Collections.Array;
using Vector3 = System.Numerics.Vector3;

namespace Terra.Game.People;

/// <summary>Reads the skeleton and the meshes of a model file, and prepares them for the shader of the crowd.</summary>
internal static class ModelReader
{
    private static readonly string[] Limbs = ["Shoulder", "UpperArm", "LowerArm", "Hand", "Fingers", "Tips", "Thumb", "Thigh", "Shin", "Foot", "Toes"];

    /// <summary>The options of a person, as the bits that the shader reads.</summary>
    public static int BitsOf(Wear wear, Wear[] options)
    {
        var bits = 0;
        for (var i = 0; i < options.Length; i++)
        {
            bits |= (wear & options[i]) != 0 ? 1 << i : 0;
        }
        return bits;
    }

    public static void ReadOptions(Variant text, System.Collections.Generic.Dictionary<Figure, Wear[]> into)
    {
        foreach (var (figure, names) in JsonSerializer.Deserialize<System.Collections.Generic.Dictionary<string, string[]>>(text.AsString())!)
        {
            into[Enum.Parse<Figure>(figure)] = [.. names.Select(Enum.Parse<Wear>)];
        }
    }

    public static T Find<T>(Node scene, string name = "*")
        where T : Node =>
        (T)scene.FindChildren(name, typeof(T).Name, true, false).First();

    /// <summary>The numbers that the art script left in the file.</summary>
    public static Dictionary Facts(Node node, string name = "options")
    {
        foreach (var one in node.FindChildren("*", string.Empty, true, false).Prepend(node))
        {
            if (one.HasMeta("extras") && one.GetMeta("extras").AsGodotDictionary() is { } facts && facts.ContainsKey(name))
            {
                return facts;
            }
        }
        throw new InvalidDataException($"A model file has no {name}. Run `bun run people` or `bun run animals`.");
    }

    /// <summary>`order` gives the number of our bone for each bone of the engine.</summary>
    public static (int[] Order, int[] Parents, Vector3[] Rests) ReadBones(Skeleton3D skeleton)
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

    /// <summary>The number of our bone for each bone of the mesh.</summary>
    public static int[] BindsOf(Skin skin, Skeleton3D skeleton, int[] order)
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
    public static ArrayMesh ForShader(Mesh mesh, int[] binds)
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

    private static Vector3 Plain(Godot.Vector3 v) => new(v.X, v.Y, v.Z);
}
