using Godot;
using Terra.Play.Civilizations;
using static Terra.Game.People.ModelReader;

namespace Terra.Game.People;

/// <summary>Reads the files of the people and the tools, and prepares them for the crowd.</summary>
internal sealed class PeopleModels
{
    public const int Levels = 4;

    /// <summary>The mesh that only makes the shadow.</summary>
    public const int Shadow = 4;

    // What a helmet hides, and what has no place over armor.
    private const Wear Hair = Wear.Cropped | Wear.Curly | Wear.Bald | Wear.Bun | Wear.HighBun | Wear.Braid | Wear.Pigtails | Wear.Bob | Wear.Hat | Wear.Veil | Wear.Wig | Wear.LongWig | Wear.SideLock | Wear.HairCloth | Wear.Cap;
    private const Wear Wide = Wear.Apron | Wear.Shawl | Wear.Drape | Wear.Collar | Wear.Necklace;

    // A farmer puts the hat on over all other clothes, and these have no place below it.
    private const Wear BelowHat = Wear.Wig | Wear.LongWig | Wear.Cap;

    private readonly Dictionary<Clothes, Bodies> _bodies = [];
    private readonly Dictionary<string, Clip> _clips;
    private readonly Dictionary<Figure, Wear[]> _pieces = [];
    private readonly Dictionary<Figure, Mesh[]> _armor = [];
    private readonly Dictionary<string, Mesh> _things = [];
    private readonly Clip[,] _moves;

    public PeopleModels()
    {
        var scene = GD.Load<PackedScene>("res://People/Models/people.glb").Instantiate();
        var skeleton = Find<Skeleton3D>(scene);
        var (order, parents, rests) = ReadBones(skeleton);
        Rig = new Rig(parents, rests);
        var facts = Facts(scene);
        _bodies[Clothes.Roman] = new Bodies(scene, skeleton, order, facts["options"]);
        ReadOptions(facts["armor"], _pieces);
        foreach (var figure in _pieces.Keys)
        {
            _armor[figure] = [.. Enumerable.Range(0, Levels).Select(level => Find<MeshInstance3D>(scene, $"{figure}Armor{level}")).Select(node => ForShader(node.Mesh, BindsOf(node.Skin, skeleton, order)))];
        }
        _clips = ClipReader.Read(Find<AnimationPlayer>(scene), skeleton, order, facts["clips"].AsString());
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

    /// <summary>The bodies of a people. The first person of it reads the file, so a city pays only for its own peoples.</summary>
    public Bodies Of(Clothes clothes) => _bodies.TryGetValue(clothes, out var known) ? known : _bodies[clothes] = Bodies.Read(Looks.FileOf(clothes));

    public Mesh Thing(string name) => _things[name];

    /// <summary>The options of a look, as the bits that the shader reads.</summary>
    public int Bits(Look look)
    {
        var (wear, options) = (look.Wear, Of(look.Clothes).Options(look.Figure));
        if ((wear & Wear.Hat) != 0 && options.Contains(Wear.Hat))
        {
            wear &= ~BelowHat;
        }
        if (ArmorBits(look) != 0)
        {
            wear &= ~Wide;
            wear &= (wear & Wear.Helmet) != 0 ? ~Hair : ~Wear.None;
        }
        return BitsOf(wear, options);
    }

    /// <summary>The same for the armor, or 0 when a person has none.</summary>
    public int ArmorBits(Look look) => _pieces.TryGetValue(look.Figure, out var pieces) ? BitsOf(look.Wear, pieces) : 0;

    // The file has a name such as `CutRightSpear` only where a spear or a bow needs other arms.
    private static Clip[,] MovesOf(Dictionary<string, Clip> clips)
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

}
