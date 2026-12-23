using Godot;
using Terra.Game.Land;
using Terra.Play.Falls;

namespace Terra.Game.Falls;

/// <summary>
/// One tree from the last blow to its logs. It turns around the edge of its stump, away from the person, and it comes to
/// rest on its crown and on the slope of the ground.
/// </summary>
internal sealed partial class FallingTree : Node3D
{
    // The branches below the trunk bend and break, so the crown is only this part of its width there.
    private const float Pressed = 0.4f;
    private const float MostRise = 0.28f;

    private readonly ShaderMaterial _wood;
    private readonly ShaderMaterial _butt;
    private readonly TreeFall _fall;
    private readonly Vector3 _axis;
    private readonly GeometryInstance3D[] _limbs = [];
    private readonly GeometryInstance3D[] _crown = [];

    public FallingTree()
        : this(default, default, null!, 0, null!)
    {
    }

    /// <param name="tree">The tree.</param>
    /// <param name="along">The way of the fall. Y is south.</param>
    /// <param name="land">The ground and the shapes of the trees.</param>
    /// <param name="detail">0 is for a tree next to the camera.</param>
    /// <param name="butt">The lower end of the trunk.</param>
    public FallingTree(PlantedTree tree, Vector2 along, LandView land, int detail, Mesh butt)
    {
        Tree = tree;
        Along = along.Normalized();
        var copy = land.Forest.CopyOf(tree);
        var shapes = land.Forest.ShapesOf(tree.Shape, detail);
        var cut = StumpMeshes.Cut * copy.Size.Y;
        var (middle, radius) = tree.TrunkAt(cut);
        var edge = middle + (Along * radius * 0.7f);
        Position = new(edge.X, copy.Place.Y + cut, edge.Y);
        _axis = Vector3.Up.Cross(new(Along.X, 0, Along.Y));
        (_wood, _butt) = (land.Paint("res://Falls/falling_tree.gdshader"), land.Paint("res://Falls/falling_tree.gdshader"));
        _butt.SetShaderParameter("cut", -9);
        var own = copy with { Place = copy.Place - Position };
        GeometryInstance3D Part(Mesh mesh, Material paint, GeometryInstance3D.ShadowCastingSetting shadow = GeometryInstance3D.ShadowCastingSetting.Off) =>
            Scatter.Make(mesh, paint, [own], shadow);
        AddChild(Part(butt, _butt));

        // The same shadow as before the last blow, so it does not jump.
        AddChild(Part(land.Forest.ShadowOf(tree.Shape), _wood, GeometryInstance3D.ShadowCastingSetting.ShadowsOnly));
        _crown = [Part(shapes[0].Mesh, _wood)];
        _limbs = [.. shapes.Skip(1).Select(shape => Part(shape.Mesh, _wood))];
        foreach (var part in _crown.Concat(_limbs))
        {
            AddChild(part);
        }

        var points = shapes[0].Mesh.SurfaceGetArrays(0);
        var (places, colors) = (points[(int)Mesh.ArrayType.Vertex].AsVector3Array(), points[(int)Mesh.ArrayType.Color].AsColorArray());
        var leaves = places.Where((_, i) => colors[i].A > 0.5f).ToArray();
        (Low, High) = (leaves.Min(point => point.Y) * copy.Size.Y, leaves.Max(point => point.Y) * copy.Size.Y);
        Wide = leaves.Max(point => new Vector2(point.X, point.Z).Length()) * copy.Size.X;
        var rise = leaves.Where(point => point.Y > StumpMeshes.Cut + 1)
            .Max(point => ((new Vector2(point.X, point.Z).Length() * Pressed) - StumpMeshes.Cut) / (point.Y - StumpMeshes.Cut));
        var far = High * 0.75f;
        var slope = Mathf.Atan((land.HeightAt(edge.X + (Along.X * far), edge.Y + (Along.Y * far)) - copy.Place.Y) / far);
        _fall = new TreeFall(Mathf.Clamp((Mathf.Pi / 2) - Mathf.Clamp(rise, 0.02f, MostRise) - slope, 0.8f, 2.1f));
    }

    public PlantedTree Tree { get; }

    public Vector2 Along { get; }

    /// <summary>The heights between which the tree has leaves, when it stands.</summary>
    public float Low { get; }

    public float High { get; }

    public float Wide { get; }

    /// <summary>Shows the tree at a moment after the last blow, in seconds.</summary>
    public void Show(float now, float winter)
    {
        Basis = new(_axis, _fall.At(now));
        _wood.SetShaderParameter("stripped", Mathf.SmoothStep(TreeFall.BranchesGo, TreeFall.TrunkGoes, now) * 1.01f);
        foreach (var paint in (ReadOnlySpan<ShaderMaterial>)[_wood, _butt])
        {
            paint.SetShaderParameter("hides", 1 - Mathf.SmoothStep(0, 1.2f, now));
            paint.SetShaderParameter("gone_part", Mathf.SmoothStep(TreeFall.TrunkGoes, TreeFall.Ends, now) * 1.01f);
        }
        foreach (var part in _limbs)
        {
            part.Visible = winter > 0.005f;
        }
        foreach (var part in _limbs.Length > 0 ? _crown : [])
        {
            part.Visible = winter < 0.995f;
        }
    }

    /// <summary>A place in the tree as it is now: the height when it stands, and the way from the trunk.</summary>
    public Vector3 At(float high, Vector3 aside) => Transform * (new Vector3(-Along.X, 0, -Along.Y) * 0.2f + aside + (Vector3.Up * (high - (StumpMeshes.Cut * Tree.Size * Tree.Stretch))));
}
