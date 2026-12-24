using Godot;
using Terra.Play.Details;

namespace Terra.Game.Land;

/// <summary>
/// One shape that a detail shows. `Mixed` is the material while another detail takes its place, pixel by pixel. With no
/// such material, the shape grows and shrinks. A shape in a group of the scene can go away with the winter.
/// </summary>
internal sealed record DetailShape(
    Mesh Mesh,
    Material Material,
    Material? Mixed = null,
    GeometryInstance3D.ShadowCastingSetting Shadow = GeometryInstance3D.ShadowCastingSetting.Off,
    StringName? Group = null);

/// <summary>
/// Many copies of one thing that stand together. Each copy has its own detail for its distance, and changes softly. The
/// card gets only the copies that it must draw, so a copy costs its triangles only in the details that show it.
/// </summary>
internal sealed partial class DetailCopies : Node3D
{
    private readonly DetailWatch _watch;
    private readonly IReadOnlyList<Copy> _copies;
    private readonly DetailShape[][] _details;
    private readonly DetailGroup _group;
    private readonly Aabb _box;
    private readonly float[] _all;
    private readonly Dictionary<(int Detail, bool Mixed), Drawn> _sets = [];
    private bool _isMoved;

    /// <param name="watch">It gives the camera to all groups.</param>
    /// <param name="copies">The places of the copies.</param>
    /// <param name="details">The shapes of each detail, from near to far. An empty list shows nothing.</param>
    /// <param name="limits">The distances between the details.</param>
    /// <param name="largest">The shape that needs the most room.</param>
    public DetailCopies(DetailWatch watch, IReadOnlyList<Copy> copies, DetailShape[][] details, float[] limits, Mesh largest)
    {
        (_watch, _copies, _details) = (watch, copies, details);
        _group = new([.. copies.Select(copy => new System.Numerics.Vector3(copy.Place.X, copy.Place.Y, copy.Place.Z))], limits);
        _box = Scatter.Around(copies, largest.GetAabb());
        _all = new float[copies.Count * Scatter.Values];
        for (var i = 0; i < copies.Count; i++)
        {
            Scatter.Write(copies[i], _all.AsSpan(i * Scatter.Values, Scatter.Values));
        }
    }

    /// <summary>Says if the shapes of a group show at this moment.</summary>
    public Func<StringName, bool> IsShown { get; init; } = _ => true;

    /// <summary>These copies take the place of older ones, and the changes that run now go on.</summary>
    public void Keep(DetailCopies old) => _group.Keep(old._group);

    /// <summary>The detail that the copy at a place shows now.</summary>
    public int? DetailAt(Vector3 place) => _group.At(new(place.X, place.Y, place.Z));

    /// <summary>Gives a copy another size or tint. Its place stays the same.</summary>
    public void Change(int copy, Copy now)
    {
        Scatter.Write(now, _all.AsSpan(copy * Scatter.Values, Scatter.Values));
        _isMoved = true;
    }

    public override void _EnterTree() => _watch.Add(this);

    public override void _ExitTree() => _watch.Remove(this);

    public void Follow(System.Numerics.Vector3 eye, float now, float reach)
    {
        if (!_group.Follow(eye, now, reach) && !_isMoved)
        {
            return;
        }
        _isMoved = false;
        foreach (var set in _sets.Values)
        {
            set.Count = 0;
        }
        var shown = _group.Shown;
        for (var i = 0; i < shown.Length; i++)
        {
            var detail = shown[i];
            Put(i, detail.Now, detail.Changes ? detail.Before : -1, detail.Since + 1);
            if (detail.Changes)
            {
                Put(i, detail.Before, detail.Now, -(detail.Since + 1));
            }
        }
        foreach (var set in _sets.Values)
        {
            set.Send();
        }
    }

    private void Put(int copy, int detail, int other, float mark)
    {
        var shapes = _details[detail];
        if (shapes.Length == 0)
        {
            return;
        }
        var isMixed = other >= 0 && _details[other].Length > 0 && shapes[0].Mixed is not null;
        if (!_sets.TryGetValue((detail, isMixed), out var set))
        {
            _sets[(detail, isMixed)] = set = new Drawn(this, shapes, isMixed);
        }
        set.Add(_all.AsSpan(copy * Scatter.Values, Scatter.Values), other < 0 ? 0 : mark);
    }

    // The copies that show the same shapes with the same material now.
    private sealed class Drawn
    {
        private readonly float[] _values;
        private readonly MultiMesh[] _many;
        private readonly Node3D _node = new();
        private bool _hadSome = true;

        public Drawn(DetailCopies owner, DetailShape[] shapes, bool isMixed)
        {
            _values = new float[owner._all.Length];
            _many = new MultiMesh[shapes.Length];
            for (var i = 0; i < shapes.Length; i++)
            {
                var shape = shapes[i];
                _many[i] = Scatter.Many(shape.Mesh, owner._copies.Count);
                _many[i].CustomAabb = owner._box;
                var part = new MultiMeshInstance3D
                {
                    Multimesh = _many[i],
                    MaterialOverride = isMixed ? shape.Mixed : shape.Material,
                    CustomAabb = owner._box,
                    CastShadow = shape.Shadow,
                };
                if (shape.Group is { } group)
                {
                    part.AddToGroup(group);
                    part.Visible = owner.IsShown(group);
                }
                _node.AddChild(part);
            }
            owner.AddChild(_node);
        }

        public int Count { get; set; }

        public void Add(ReadOnlySpan<float> copy, float mark)
        {
            var place = _values.AsSpan(Count * Scatter.Values, Scatter.Values);
            copy.CopyTo(place);
            place[^1] = mark;
            Count++;
        }

        public void Send()
        {
            if (Count == 0 && !_hadSome)
            {
                return;
            }
            _hadSome = Count > 0;
            _node.Visible = _hadSome;
            foreach (var many in _hadSome ? _many : [])
            {
                RenderingServer.MultimeshSetBuffer(many.GetRid(), _values);
                many.VisibleInstanceCount = Count;
            }
        }
    }
}
