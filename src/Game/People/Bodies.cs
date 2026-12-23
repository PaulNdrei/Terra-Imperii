using Godot;
using static Terra.Game.People.ModelReader;

namespace Terra.Game.People;

/// <summary>The six figures of one people, with all levels of detail, and the parts that only some persons have.</summary>
internal sealed class Bodies
{
    private readonly Mesh[,] _figures = new Mesh[Enum.GetValues<Figure>().Length, PeopleModels.Shadow + 1];
    private readonly Dictionary<Figure, Wear[]> _options = [];

    /// <param name="scene">The model file.</param>
    /// <param name="skeleton">Its skeleton.</param>
    /// <param name="order">The number of our bone for each bone of the skeleton.</param>
    /// <param name="options">The list of the art script.</param>
    public Bodies(Node scene, Skeleton3D skeleton, int[] order, Variant options)
    {
        ReadOptions(options, _options);
        foreach (var figure in Enum.GetValues<Figure>())
        {
            for (var level = 0; level <= PeopleModels.Shadow; level++)
            {
                var node = Find<MeshInstance3D>(scene, $"{figure}{level}");
                _figures[(int)figure, level] = ForShader(node.Mesh, BindsOf(node.Skin, skeleton, order));
            }
        }
    }

    public static Bodies Read(string file)
    {
        var scene = GD.Load<PackedScene>($"res://People/Models/{file}.glb").Instantiate();
        var skeleton = Find<Skeleton3D>(scene);
        var bodies = new Bodies(scene, skeleton, ReadBones(skeleton).Order, Facts(scene)["options"]);
        scene.Free();
        return bodies;
    }

    public Wear[] Options(Figure figure) => _options[figure];

    public Mesh Figure(Figure figure, int level) => _figures[(int)figure, level];
}
