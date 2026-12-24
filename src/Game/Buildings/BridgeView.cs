using Godot;
using Terra.Game.Farms;
using Terra.Game.Land;
using Terra.Play.Build;
using Terra.Sim.Buildings;
using Terra.Sim.Terrain;

namespace Terra.Game.Buildings;

/// <summary>One bridge on the screen, from the first posts to the ready one. Each piece comes softly to its place.</summary>
internal sealed partial class BridgeView : Node3D
{
    private const float Seconds = 0.9f;
    private const float SpanLength = 4;
    private const float RampLength = 2;

    // The form of the posts in `footbridge.py`: from the middle, over the floor and below it, and how far the foot goes out.
    private const float Side = 1.09f;
    private const float Post = 0.12f;
    private const float Top = 1.1f;
    private const float Deep = 4.6f;
    private const float Foot = 0.42f;

    // The snow of a thing counts from its origin, and the floor of a bridge must have some.
    private const float Below = 4;

    private readonly LandView _land;
    private readonly Paints _paints;
    private readonly DeckWork _work;
    private readonly DeckPieces _pieces;
    private readonly Dictionary<DeckPiece, Piece> _parts = [];
    private readonly MeshInstance3D _whole = new() { Visible = false };
    private readonly MeshInstance3D _heads = new() { Visible = false };
    private readonly MeshInstance3D _waves = new() { Visible = false };
    private readonly Vector2 _front;
    private readonly Vector2 _ahead;
    private float _progress = -1;
    private float _glow;
    private float _headsShown;
    private bool _isSettled;

    public BridgeView(LandView land, Paints paints, Building building)
    {
        (_land, _paints, Building) = (land, paints, building);
        (_work, _pieces) = (new(building), DeckPieces.Of(ModelNames.Of(building.Type, building.Builders)));
        _ahead = building.Turn switch { 0 => Vector2.Up, 1 => Vector2.Right, 2 => Vector2.Down, _ => Vector2.Left };
        var middle = new Vector2(building.Middle.X, building.Middle.Z) / 1000;
        _front = middle - (_ahead * _work.Length / 2);
        Position = new(middle.X, _land.FloorOf(building, _front.X, _front.Y) - Below, middle.Y);
        AddChild(new MeshInstance3D
        {
            Mesh = Patch.Over(land, [.. building.Cells().Where(cell => !Crossings.IsOver(building, cell))], 3, 1.12f, 0.025f),
            MaterialOverride = paints.Yard,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            TopLevel = true,
        });
        _whole.MaterialOverride = paints.Solid;
        _waves.MaterialOverride = land.Paint("res://Buildings/ripple.gdshader");
        _waves.MaterialOverride.RenderPriority = 1;
        _waves.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        var heads = new DeckPieces.Weld(_pieces, Place);
        heads.Stand("Heads", 0, 1);
        _heads.Mesh = heads.Build();
        foreach (var part in (MeshInstance3D[])[_whole, _heads, _waves])
        {
            AddChild(part);
        }
    }

    public Building Building { get; }

    public bool IsHovered { get; set; }

    public bool IsDown { get; private set; }

    /// <summary>The speed of the game, or 0 in a pause.</summary>
    public int Speed { get; set; } = 1;

    public bool IsReady => _progress >= 1;

    /// <summary>The rules know it no more, and what is left of it goes away.</summary>
    public bool IsGone { get; private set; }

    /// <summary>Shows the bridge at a part of its work, from 0 to 1000.</summary>
    public void Show(int progress, bool isDown)
    {
        var isFirst = _progress < 0;
        IsDown = isDown;
        if (_progress == progress / 1000f)
        {
            return;
        }
        _progress = progress / 1000f;
        _isSettled = false;
        if (isFirst)
        {
            Follow(float.MaxValue);
        }
    }

    /// <summary>What is left of it goes away softly, and then this node too.</summary>
    public void Leave() => (IsGone, _progress, _isSettled, Speed) = (true, 0, false, Math.Max(1, Speed));

    public void BecomeGhost(Color answer)
    {
        Show(1000, false);
        foreach (var part in GetChildren().OfType<MeshInstance3D>())
        {
            part.Visible = part == _whole;
            part.MaterialOverride = _paints.Ghost;
            part.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            part.SetInstanceShaderParameter("answer", answer);
        }
        SetProcess(false);
    }

    /// <summary>The place in metres from the middle line and from the front end.</summary>
    public Vector2 Local(Vector2 at) => new((at - _front).Dot(_ahead.Orthogonal()), (at - _front).Dot(_ahead));

    public Vector2 World(float lateral, float along) => _front + (_ahead.Orthogonal() * lateral) + (_ahead * along);

    /// <summary>The height for the feet of a builder: on the floor that already lies, or on the ground.</summary>
    public float StandAt(Vector2 at) => Local(at).Y is var along && along >= 0 && along <= _work.FloorTo(_progress)
        ? _land.FloorOf(Building, at.X, at.Y)
        : _land.HeightAt(at.X, at.Y);

    /// <summary>The front of a post that a builder hits, with its Z to the post. There are four places.</summary>
    public Transform3D Work(int number)
    {
        var last = _work.PostsAt(_progress);
        var side = number % 2 == 0 ? 1 : -1;

        // At the first posts, two people stand inside and two outside.
        var isOutside = number >= 2 && last == 0;
        var along = number >= 2 && !isOutside ? _work.PostsBefore(last) : last;
        var at = World(side * (Side + (isOutside ? Post : -Post)), Mathf.Max(along, 0.05f));
        var way = _ahead.Orthogonal() * side * (isOutside ? -1 : 1);
        return new(new Basis(Vector3.Up, Mathf.Atan2(way.X, way.Y)), new(at.X, StandAt(at), at.Y));
    }

    /// <summary>The stack of the wood that the carriers bring, beside the way to the bridge. More blocks go away from the water.</summary>
    public Transform3D Store
    {
        get
        {
            var at = World(-3.2f, 0.4f);
            return new(new Basis(Vector3.Up, Mathf.Atan2(_ahead.Y, -_ahead.X)), new(at.X, _land.HeightAt(at.X, at.Y), at.Y));
        }
    }

    /// <summary>The four corners of the ground that it covers.</summary>
    public Vector2[] Outline(float wide) =>
        [World(-wide, 0), World(wide, 0), World(wide, _work.Length), World(-wide, _work.Length)];

    /// <summary>The four corners of the ground below the stack.</summary>
    public Vector2[] StoreGround => [World(-4.4f, -4.6f), World(-2, -4.6f), World(-2, 2.1f), World(-4.4f, 2.1f)];

    public override void _Process(double delta)
    {
        if (!_isSettled)
        {
            Follow((float)delta * Speed / Seconds);
        }
        var glow = IsHovered ? 1f : 0f;
        if (_glow != glow)
        {
            _glow = Mathf.MoveToward(_glow, glow, (float)delta * 7);
            foreach (var part in _parts.Values.Select(part => part.Node).Append(_whole).Append(_heads))
            {
                part.SetInstanceShaderParameter("glow", _glow);
            }
        }
    }

    private void Follow(float step)
    {
        var isDone = true;
        foreach (var piece in _work.Pieces)
        {
            var goal = _work.Stands(piece, _progress) && !IsGone ? 1f : 0f;
            if (!_parts.TryGetValue(piece, out var part))
            {
                if ((goal == 0 && !_whole.Visible) || (_progress >= 1 && step > 1))
                {
                    continue;
                }
                _parts[piece] = part = new() { Shown = _whole.Visible ? 1 : 0, Node = new() { Mesh = Mesh([piece]), CastShadow = GeometryInstance3D.ShadowCastingSetting.On } };
                AddChild(part.Node);
            }
            part.Shown = Mathf.MoveToward(part.Shown, goal, step);
            Paint(part.Node, part.Shown);
            isDone &= part.Shown == goal;
        }
        _headsShown = Mathf.MoveToward(_headsShown, _progress > 0 && !IsGone ? 1 : 0, step);
        isDone &= _headsShown is 0 or 1;
        Waves();
        _isSettled = isDone;
        if (isDone && IsGone)
        {
            QueueFree();
            return;
        }

        // A ready bridge is one mesh.
        var isWhole = isDone && _progress >= 1;
        if (isWhole)
        {
            _whole.Mesh ??= Mesh(_work.Pieces);
        }
        _whole.Visible = isWhole;
        Paint(_heads, isWhole ? 0 : _headsShown);
        foreach (var part in _parts.Values)
        {
            part.Node.Visible = !isWhole && part.Shown > 0;
        }
    }

    private void Paint(MeshInstance3D part, float shown)
    {
        part.Visible = shown > 0;
        part.MaterialOverride = shown < 1 ? _paints.Fading : _paints.Solid;
        part.SetInstanceShaderParameter("shown", shown);
        part.SetInstanceShaderParameter("built", 1000f);
        part.SetInstanceShaderParameter("glow", _glow);
    }

    private ArrayMesh Mesh(IReadOnlyList<DeckPiece> pieces)
    {
        var weld = new DeckPieces.Weld(_pieces, Place);
        foreach (var (part, span, from, to) in pieces)
        {
            var number = span + Building.Column + Building.Row;
            var isRamp = _work.IsRamp(span);
            var length = isRamp ? RampLength : SpanLength;

            // The model of a ramp begins on the bank.
            var (start, end) = isRamp && span > 0 ? (to, from) : (from, to);
            switch (part)
            {
                case DeckPart.Piles:
                    weld.Stand(_pieces.Pick("Piles", number), to, 1);
                    break;
                case DeckPart.Beams:
                    weld.Lay("Beams", from, to, SpanLength);
                    break;
                case DeckPart.Floor:
                    weld.Lay(isRamp ? "RampFloor" : _pieces.Pick("Floor", number), start, end, length);
                    break;
                default:
                    weld.Lay(isRamp ? "RampRail" : _pieces.Pick("Rail", number), start, end, length);
                    if (isRamp && span > 0)
                    {
                        weld.Stand("Heads", to, -1);
                    }
                    break;
            }
        }
        if (pieces.Count == _work.Pieces.Count)
        {
            weld.Stand("Heads", 0, 1);
        }
        return weld.Build();
    }

    // Where the piles stand in the water, it makes small waves.
    private void Waves()
    {
        const float reach = 0.8f;
        List<Vector3> points = [];
        List<Vector2> spots = [];
        foreach (var piece in _work.Pieces.Where(piece => piece.Part == DeckPart.Piles && (_parts.TryGetValue(piece, out var part) ? part.Shown > 0.5f : _progress >= 1)))
        {
            foreach (var side in (int[])[-1, 1])
            {
                var post = World(side * Side, piece.To);
                var (water, top) = (_land.WaterAt(post.X, post.Y), _land.FloorOf(Building, post.X, post.Y) + Top);
                var at = World(side * (Side + (Foot * (top - water) / (Top + Deep))), piece.To);
                if (_land.DepthAt(at.X, at.Y) < 0.1f)
                {
                    continue;
                }
                var middle = new Vector3(at.X, water + 0.03f, at.Y) - Position;
                foreach (var corner in (Vector2[])[new(-1, -1), new(1, -1), new(1, 1), new(-1, -1), new(1, 1), new(-1, 1)])
                {
                    points.Add(middle + (new Vector3(corner.X, 0, corner.Y) * reach));
                    spots.Add(corner);
                }
            }
        }
        _waves.Visible = points.Count > 0;
        if (points.Count == 0)
        {
            return;
        }
        var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Godot.Mesh.ArrayType.Max);
        arrays[(int)Godot.Mesh.ArrayType.Vertex] = points.ToArray();
        arrays[(int)Godot.Mesh.ArrayType.Normal] = points.Select(_ => Vector3.Up).ToArray();
        arrays[(int)Godot.Mesh.ArrayType.TexUV] = spots.ToArray();
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Godot.Mesh.PrimitiveType.Triangles, arrays);
        _waves.Mesh = mesh;
    }

    // From the bridge to this node.
    private Vector3 Place(float lateral, float along, float high)
    {
        var at = World(lateral, along);
        return new Vector3(at.X, _land.FloorOf(Building, at.X, at.Y) + high, at.Y) - Position;
    }

    private sealed class Piece
    {
        public required MeshInstance3D Node { get; init; }

        public float Shown { get; set; }
    }
}
