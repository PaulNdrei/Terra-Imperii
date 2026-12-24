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
    private readonly ShaderMaterial _wood;
    private readonly ShaderMaterial _butt;
    private readonly TreeFall _fall;
    private readonly Vector3 _axis;
    private readonly float _rest;
    private readonly Node3D _end = null!;
    private readonly GeometryInstance3D[] _limbs = [];
    private readonly GeometryInstance3D[] _crown = [];

    public FallingTree()
        : this(default, default, null!, 0, null!, null!, 1)
    {
    }

    /// <param name="tree">The tree.</param>
    /// <param name="along">The way of the fall. Y is south.</param>
    /// <param name="land">The ground and the shapes of the trees.</param>
    /// <param name="detail">0 is for a tree next to the camera.</param>
    /// <param name="butt">The lower end of the trunk.</param>
    /// <param name="form">The room of the crown.</param>
    /// <param name="lengths">The trunk is so many logs long.</param>
    public FallingTree(PlantedTree tree, Vector2 along, LandView land, int detail, Mesh butt, CrownForm form, int lengths)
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
        Thick = radius;
        Long = lengths * Goods.GoodMeshes.LogLength;
        var core = TreeMeshes.TrunkAt(tree.Shape, StumpMeshes.Cut);
        _wood.SetShaderParameter("core", new Vector3(core.Aside.X, core.Aside.Y, ThickAt(1) / copy.Size.X));
        _wood.SetShaderParameter("core_top", (cut + (Long * 0.95f)) / copy.Size.Y);
        var own = copy with { Place = copy.Place - Position };
        GeometryInstance3D Part(Mesh mesh, Material paint, GeometryInstance3D.ShadowCastingSetting shadow = GeometryInstance3D.ShadowCastingSetting.Off) =>
            Scatter.Make(mesh, paint, [own], shadow);
        AddChild(_end = Part(butt, _butt));

        // The same shadow as before the last blow, so it does not jump.
        AddChild(Part(land.Forest.ShadowOf(tree.Shape), _wood, GeometryInstance3D.ShadowCastingSetting.ShadowsOnly));
        _crown = [Part(shapes[0].Mesh, _wood)];
        _limbs = [.. shapes.Skip(1).Take(1).Select(shape => Part(shape.Mesh, _wood))];
        foreach (var part in _crown.Concat(_limbs))
        {
            AddChild(part);
        }

        (Low, High, Wide) = (form.Low * copy.Size.Y, form.High * copy.Size.Y, form.Wide * copy.Size.X);
        var far = High * 0.75f;
        var slope = Mathf.Atan((land.HeightAt(edge.X + (Along.X * far), edge.Y + (Along.Y * far)) - copy.Place.Y) / far);
        _fall = new TreeFall(Mathf.Clamp((Mathf.Pi / 2) - form.Rise - slope, 0.8f, 2.1f));

        // Without its crown, the trunk goes down until it touches the ground with its lower side.
        float Down(float share)
        {
            var far = Long * share;
            var ground = land.HeightAt(edge.X + (Along.X * far), edge.Y + (Along.Y * far));
            return Mathf.Atan((Position.Y - ground - ThickAt(share) + (Thick * 0.7f)) / far);
        }
        _rest = (Mathf.Pi / 2) + Mathf.Clamp(Mathf.Min(Down(1), Down(0.6f)), -0.7f, 0.7f);
    }

    public PlantedTree Tree { get; }

    public Vector2 Along { get; }

    /// <summary>The heights between which the tree has leaves, when it stands.</summary>
    public float Low { get; }

    public float High { get; }

    public float Wide { get; }

    /// <summary>The radius of the trunk at the cut.</summary>
    public float Thick { get; }

    /// <summary>The length of the trunk that becomes logs.</summary>
    public float Long { get; }

    /// <summary>The radius of the trunk at a part of its length.</summary>
    public float ThickAt(float share) => Mathf.Lerp(Thick, Mathf.Max(Thick * 0.62f, Goods.GoodMeshes.LogRadius * 1.1f), share);

    /// <summary>The middle of the trunk, so far from the cut, in the space of this tree.</summary>
    public Vector3 Middle(float far) => (new Vector3(-Along.X, 0, -Along.Y) * Thick * 0.7f) + (Vector3.Up * far);

    /// <summary>Shows the tree at a moment after the last blow, in seconds.</summary>
    public void Show(float now, float winter)
    {
        Basis = new(_axis, Mathf.Lerp(_fall.At(now), _rest, Mathf.SmoothStep(TreeFall.BranchesGo + 0.2f, TreeFall.Bare, now)));
        _wood.SetShaderParameter("stripped", Mathf.SmoothStep(TreeFall.BranchesGo, TreeFall.Bare - 0.4f, now) * 1.01f);
        _wood.SetShaderParameter("trimmed", Mathf.SmoothStep(TreeFall.BranchesGo + 0.4f, TreeFall.Bare, now));
        foreach (var paint in (ReadOnlySpan<ShaderMaterial>)[_wood, _butt])
        {
            paint.SetShaderParameter("hides", 1 - Mathf.SmoothStep(0, 1.2f, now));
        }

        // The cut end goes softly into the cut end of the first log.
        _end.Position = Vector3.Up * 0.09f * Mathf.SmoothStep(TreeFall.Bare - 0.5f, TreeFall.Bare, now);
        if (now >= TreeFall.Bare)
        {
            // The logs are the trunk now, and all that is left of the tree is inside them.
            foreach (var part in GetChildren().OfType<Node3D>())
            {
                part.Visible = false;
            }
            return;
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
