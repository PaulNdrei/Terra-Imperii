using Godot;
using Terra.Play.Build;

namespace Terra.Game.Buildings;

/// <summary>
/// The logs, the boards and the piles of a bridge that is not ready. Each one is a thing of its own while people carry it.
/// A span with all its things in place is one mesh.
/// </summary>
internal sealed partial class DeckItems : Node3D
{
    private const float FadeSeconds = 0.5f;

    private static readonly Color Hemp = new("b59a6a");

    private readonly DeckWork _work;
    private readonly DeckCrew _crew;
    private readonly DeckMeshes _meshes;
    private readonly Func<Vector3, Vector3> _place;
    private readonly Dictionary<DeckItem, Thing> _parts = [];
    private readonly Dictionary<DeckPiece, MeshInstance3D> _pieces = [];
    private readonly Dictionary<int, MeshInstance3D> _ropes = [];

    /// <param name="work">The parts of the bridge.</param>
    /// <param name="crew">The people and the things in their hands.</param>
    /// <param name="meshes">The meshes of the things at their last place.</param>
    /// <param name="place">From a place of the crew to this node: to the side, high over the floor, and along.</param>
    public DeckItems(DeckWork work, DeckCrew crew, DeckMeshes meshes, Func<Vector3, Vector3> place)
    {
        (_work, _crew, _meshes, _place) = (work, crew, meshes, place);
    }

    /// <summary>Calls this for each mesh, to give it its look.</summary>
    public required Action<MeshInstance3D, float> Paint { get; init; }

    /// <summary>Puts each thing where the crew has it.</summary>
    /// <param name="seconds">The time since the last picture, or 0 when all things are where they are from the start.</param>
    public void Follow(float seconds)
    {
        foreach (var piece in _work.Pieces)
        {
            var items = _crew.Items.Where(item => item.Part == piece.Part && item.Span == piece.Span);
            var isWhole = items.All(_crew.IsPlaced) && items.All(IsClear);
            if (isWhole && !_pieces.ContainsKey(piece))
            {
                _pieces[piece] = Add(_meshes.Of(piece));
            }
            if (_pieces.TryGetValue(piece, out var all))
            {
                all.Visible = isWhole;
            }
            foreach (var item in items)
            {
                Set(item, isWhole ? null : _crew.PoseOf(item), seconds);
            }
        }
        foreach (var person in _crew.People.Concat(_ropes.Keys).ToHashSet())
        {
            Pull(person);
        }
    }

    // No thing of the bridge is on its way out of the picture or into it.
    private bool IsClear(DeckItem item) => !_parts.TryGetValue(item, out var thing) || !thing.Part.Visible || thing.Shown >= 1;

    private void Set(DeckItem item, DeckPose? pose, float seconds)
    {
        if (!_parts.TryGetValue(item, out var thing))
        {
            if (pose is null)
            {
                return;
            }
            _parts[item] = thing = new(Add(_meshes.Of(item)), Frame(item, _crew.Plan.Rest(item)).AffineInverse());
            thing.Part.Visible = false;
        }

        // When nobody has it in the hands, it comes softly: the player builds alone, or took the body of a carrier away.
        var isFar = thing.Pose is { } last && pose is { } to && System.Numerics.Vector3.Distance(last.Tail, to.Tail) > 1 + (8 * seconds);
        var goes = thing.Part.Visible && isFar && !_crew.IsMoving(item) && seconds > 0;
        var before = thing.Shown;
        thing.Shown = goes ? thing.Shown - (seconds / FadeSeconds) : thing.Part.Visible ? Math.Min(thing.Shown + (seconds / FadeSeconds), 1)
            : seconds > 0 && !_crew.IsMoving(item) ? 0 : 1;
        if (goes && thing.Shown > 0)
        {
            Paint(thing.Part, thing.Shown);
            return;
        }
        thing.Pose = pose;
        thing.Part.Visible = pose is not null;
        if (pose is { } now)
        {
            thing.Shown = Math.Max(thing.Shown, 0);
            thing.Part.Transform = Frame(item, now) * thing.Back;
            if (before != thing.Shown)
            {
                Paint(thing.Part, Math.Max(thing.Shown, 0.01f));
            }
        }
    }

    // A thing keeps its form, so its frame comes from its two ends.
    private Transform3D Frame(DeckItem item, DeckPose pose)
    {
        var (tail, front) = (_place(new(pose.Tail.X, pose.Tail.Y, pose.Tail.Z)), _place(new(pose.Front.X, pose.Front.Y, pose.Front.Z)));
        var way = (front - tail).Normalized();

        // A pile stands up, and the other things turn around on the shoulder.
        var up = item.Part == DeckPart.Piles ? _place(Vector3.Right) - _place(Vector3.Zero) : Vector3.Up;
        var side = up.Cross(way).Normalized();
        return new Transform3D(new Basis(side, way.Cross(side), way), tail).RotatedLocal(Vector3.Back, pose.Roll);
    }

    // The rope goes over the shoulder to both piles of a load.
    private void Pull(int person)
    {
        if (_crew.RopeOf(person) is not { } ends)
        {
            if (_ropes.Remove(person, out var old))
            {
                old.QueueFree();
            }
            return;
        }
        if (!_ropes.TryGetValue(person, out var rope))
        {
            _ropes[person] = rope = Add(new());
        }
        var feet = _crew.At(person).Feet;
        var hand = _place(new(feet.X + 0.18f, 1.3f, feet.Y - 0.08f));
        var tool = new SurfaceTool();
        tool.Begin(Mesh.PrimitiveType.Triangles);
        foreach (var end in (System.Numerics.Vector3[])[ends.Left, ends.Right])
        {
            var to = _place(new(end.X, end.Y + 0.1f, end.Z - 0.12f));
            var (across, up) = ((to - hand).Cross(Vector3.Up).Normalized() * 0.018f, Vector3.Up * 0.018f);
            Vector3[] ring = [across, up, -across, -up];
            for (var i = 0; i < 4; i++)
            {
                var (a, b) = (ring[i], ring[(i + 1) % 4]);
                tool.SetColor(Hemp);
                tool.SetNormal((a + b).Normalized());
                foreach (var point in (Vector3[])[hand + a, to + a, to + b, hand + a, to + b, hand + b])
                {
                    tool.AddVertex(point);
                }
            }
        }
        rope.Mesh = tool.Commit();
    }

    private MeshInstance3D Add(ArrayMesh mesh)
    {
        var part = new MeshInstance3D { Mesh = mesh };
        AddChild(part);
        Paint(part, 1);
        return part;
    }

    private sealed class Thing(MeshInstance3D part, Transform3D back)
    {
        public MeshInstance3D Part { get; } = part;

        public Transform3D Back { get; } = back;

        public DeckPose? Pose { get; set; }

        public float Shown { get; set; } = 1;
    }
}
