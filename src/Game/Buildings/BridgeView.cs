using Godot;
using Terra.Game.Farms;
using Terra.Game.Land;
using Terra.Play.Build;
using Terra.Sim.Buildings;
using Terra.Sim.Terrain;

namespace Terra.Game.Buildings;

/// <summary>
/// One bridge on the screen, from the first posts to the ready one. The logs come out of the floor, the boards lie down one
/// by one, and the piles come from above and go into the bed of the river with each stroke.
/// </summary>
internal sealed partial class BridgeView : Node3D
{
    private const float FadeSeconds = 0.6f;
    private const float SpanLength = 4;
    private const float RampLength = 2;

    // The form of the posts in `footbridge.py`: from the middle, over the floor and below it, and how far the foot goes out.
    private const float Side = 1.09f;
    private const float Post = 0.12f;
    private const float Top = 1.1f;
    private const float Deep = 4.6f;
    private const float Foot = 0.42f;

    // A pile comes from this high, and stands on the bed of the river when so much of it is still too high.
    private const float FromAbove = 6;
    private const float OnBed = 2.1f;
    private const float Coming = 0.3f;
    private const int Strokes = 4;

    // The builders stand this far behind the end of the floor to nail a board.
    private const float BehindEdge = 0.15f;

    // The snow of a thing counts from its origin, and the floor of a bridge must have some.
    private const float Below = 4;

    private readonly LandView _land;
    private readonly Paints _paints;
    private readonly DeckWork _work;
    private readonly DeckPieces _pieces;
    private readonly Dictionary<DeckPiece, MeshInstance3D> _parts = [];

    // The boards that the mesh of each floor has.
    private readonly Dictionary<DeckPiece, int> _boards = [];
    private readonly MeshInstance3D _whole = new() { Visible = false };
    private readonly MeshInstance3D _heads = new() { Visible = false };
    private readonly MeshInstance3D _yard;
    private readonly Vector2 _front;
    private readonly Vector2 _ahead;
    private float _progress = -1;
    private float _shown;
    private float _left = 1;
    private float _glow;
    private int _piles;

    public BridgeView(LandView land, Paints paints, Building building)
    {
        (_land, _paints, Building) = (land, paints, building);
        (_work, _pieces) = (new(building), DeckPieces.Of(ModelNames.Of(building.Type, building.Builders)));
        _ahead = building.Turn switch { 0 => Vector2.Up, 1 => Vector2.Right, 2 => Vector2.Down, _ => Vector2.Left };
        var middle = new Vector2(building.Middle.X, building.Middle.Z) / 1000;
        _front = middle - (_ahead * _work.Length / 2);
        Position = new(middle.X, _land.FloorOf(building, _front.X, _front.Y) - Below, middle.Y);

        // The feet of the people keep the ground bare, also a little before the first board.
        Cell[] earth = [.. building.Cells().Where(cell => !Crossings.IsOver(building, cell)), .. Crossings.Mouths(building)];
        _yard = new MeshInstance3D
        {
            Mesh = Patch.Over(land, earth, 3, 1.12f, 0.025f),
            MaterialOverride = paints.Yard,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            TopLevel = true,
        };
        _whole.MaterialOverride = paints.Solid;
        var heads = new DeckPieces.Weld(_pieces, Place);
        heads.Stand("Heads", 0, 1);
        _heads.Mesh = heads.Build();
        foreach (var part in (MeshInstance3D[])[_yard, _whole, _heads])
        {
            AddChild(part);
        }
    }

    public Building Building { get; }

    public bool IsHovered { get; set; }

    /// <summary>The speed of the game, or 0 in a pause.</summary>
    public int Speed { get; set; } = 1;

    public bool IsReady => _progress >= 1;

    /// <summary>The rules know it no more, and what is left of it goes away.</summary>
    public bool IsGone { get; private set; }

    /// <summary>Shows the bridge at a part of its work, from 0 to 1000. A demolition goes the other way.</summary>
    public void Show(int progress)
    {
        var isFirst = _progress < 0;
        _progress = progress / 1000f;
        if (isFirst)
        {
            _shown = _progress;
            Draw();
        }
    }

    /// <summary>What is left of it goes away softly, and then this node too.</summary>
    public void Leave()
    {
        (IsGone, IsHovered) = (true, false);
        _land.StirAt(this, []);
    }

    public void BecomeGhost(Color answer)
    {
        Show(1000);
        foreach (var part in GetChildren().OfType<MeshInstance3D>())
        {
            part.Visible = part == _whole;
            part.MaterialOverride = _paints.Ghost;
            part.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            part.SetInstanceShaderParameter("answer", answer);
        }
        _land.StirAt(this, []);
        SetProcess(false);
    }

    /// <summary>The place in metres from the middle line and from the front end.</summary>
    public Vector2 Local(Vector2 at) => new((at - _front).Dot(_ahead.Orthogonal()), (at - _front).Dot(_ahead));

    public Vector2 World(float lateral, float along) => _front + (_ahead.Orthogonal() * lateral) + (_ahead * along);

    /// <summary>The height for the feet of a builder: on the floor that already lies, or on the ground.</summary>
    public float StandAt(Vector2 at) => Local(at).Y is var along && along >= 0 && along <= _work.FloorTo(_shown) + 0.1f
        ? _land.FloorOf(Building, at.X, at.Y)
        : _land.HeightAt(at.X, at.Y);

    /// <summary>
    /// What a builder hits, with its Z to that thing. There are four places: two at the end of the floor and two at the
    /// posts before. At the end, the people nail the boards, and then hit the piles.
    /// </summary>
    public (Transform3D Place, bool IsBoard) Work(int number)
    {
        var last = _work.PostsAt(_shown);
        var side = number % 2 == 0 ? 1 : -1;
        if (number < 2 && _work.NailsAt(_shown) is { } boards)
        {
            var edge = World(side * Side * 0.5f, boards - BehindEdge);
            return (Facing(_ahead, edge), true);
        }

        // At the first posts, two people stand inside and two outside.
        var isOutside = number >= 2 && last == 0;
        var along = number >= 2 && !isOutside ? _work.PostsBefore(last) : last;
        var at = World(side * (Side + (isOutside ? Post : -Post)), Mathf.Max(along, 0.05f));
        return (Facing(_ahead.Orthogonal() * side * (isOutside ? -1 : 1), at), false);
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
    /// <param name="wide">From the middle line to the sides.</param>
    /// <param name="more">The ground before both ends.</param>
    public Vector2[] Outline(float wide, float more = 0) =>
        [World(-wide, -more), World(wide, -more), World(wide, _work.Length + more), World(-wide, _work.Length + more)];

    /// <summary>The four corners of the ground below the stack.</summary>
    public Vector2[] StoreGround => [World(-4.4f, -4.6f), World(-2, -4.6f), World(-2, 2.1f), World(-4.4f, 2.1f)];

    /// <summary>A bridge over flat water, for a photo.</summary>
    public static ArrayMesh Photo(DeckPieces pieces)
    {
        const float end = SpanLength + (2 * RampLength);
        var weld = new DeckPieces.Weld(pieces, (lateral, along, high) =>
            new(-lateral, high + (0.9f * Mathf.Sin(Mathf.Pi * Mathf.Clamp(along / end, 0, 1))), (end / 2) - along));
        weld.Lay("Beams", 0, RampLength, SpanLength);
        weld.Lay("Beams", RampLength, end - RampLength, SpanLength);
        weld.Lay("Beams", end - RampLength, end, SpanLength);
        weld.Lay("RampFloor", 0, RampLength, RampLength);
        weld.Lay("Floor1", RampLength, end - RampLength, SpanLength);
        weld.Lay("RampFloor", end, end - RampLength, RampLength);
        weld.Lay("RampRail", 0, RampLength, RampLength);
        weld.Lay("Rail1", RampLength, end - RampLength, SpanLength);
        weld.Lay("RampRail", end, end - RampLength, RampLength);
        weld.Stand("Heads", 0, 1);
        weld.Stand("Heads", end, -1);
        foreach (var along in (float[])[RampLength, end - RampLength])
        {
            weld.Stand("Cap1", along, 1);
        }
        return weld.Build();
    }

    public override void _Process(double delta)
    {
        if (IsGone)
        {
            _left = Mathf.MoveToward(_left, 0, (float)delta / FadeSeconds);
            Draw();
            if (_left <= 0)
            {
                QueueFree();
            }
        }
        else if (_shown != _progress)
        {
            // The rules count the work in small steps, and a pile must not jump with them.
            _shown = Mathf.Lerp(_shown, _progress, 1 - Mathf.Exp(-5 * (float)delta * Speed));
            _shown = Mathf.Abs(_shown - _progress) < 0.0005f ? _progress : _shown;
            Draw();
        }
        var glow = IsHovered ? 1f : 0f;
        if (_glow != glow)
        {
            _glow = Mathf.MoveToward(_glow, glow, (float)delta * 7);
            foreach (var part in _parts.Values.Append(_whole).Append(_heads))
            {
                part.SetInstanceShaderParameter("glow", _glow);
            }
        }
    }

    private void Draw()
    {
        // A ready bridge is one mesh.
        var isWhole = _shown >= 1;
        if (isWhole)
        {
            _whole.Mesh ??= Whole();
        }
        Paint(_whole, isWhole ? _left : 0);
        Paint(_heads, isWhole ? 0 : Mathf.Min(_left, _shown * 40));
        _yard.SetInstanceShaderParameter("shown", Mathf.Min(_left, _shown * 40));
        foreach (var piece in _work.Pieces)
        {
            var done = _work.Done(piece, _shown);
            if (done > 0 && !isWhole && !_parts.ContainsKey(piece))
            {
                _parts[piece] = new() { Mesh = Mesh(piece) };
                AddChild(_parts[piece]);
            }
            if (_parts.TryGetValue(piece, out var part))
            {
                Set(part, piece, isWhole ? 0 : done);
            }
        }
        var piles = _work.Pieces.Count(piece => piece.Part == DeckPart.Piles && _work.Done(piece, _shown) > Coming);
        if (piles != _piles && !IsGone)
        {
            _piles = piles;
            Stir();
        }
    }

    // Where a piece is on its way to its place.
    private void Set(MeshInstance3D part, DeckPiece piece, float done)
    {
        var shown = done > 0 ? _left : 0;
        switch (piece.Part)
        {
            case DeckPart.Beams:
                // The people push the logs out below the floor. The floor is bent and a log is not, so it goes lower on its way.
                part.Position = (Place(0, piece.From, 0) - Place(0, piece.To, 0) + (Vector3.Down * 0.4f)) * (1 - Mathf.SmoothStep(0, 1, done));
                break;
            case DeckPart.Floor:
                var all = _work.Boards(piece);
                var boards = Mathf.FloorToInt(done * all);
                if (boards > 0 && boards != _boards.GetValueOrDefault(piece, all))
                {
                    part.Mesh = Mesh(piece, boards < all ? _work.FloorTo(_shown) : float.MaxValue);
                    _boards[piece] = boards;
                }
                shown = boards > 0 ? shown : 0;
                break;
            case DeckPart.Piles:
                part.Position = Vector3.Up * TooHigh(done);
                shown = Mathf.Min(shown, done / Coming * 3);
                break;
            case DeckPart.Cap or DeckPart.Rail:
                shown = Mathf.Min(shown, done);
                break;
        }
        Paint(part, shown);
    }

    // A pile comes down to the bed of the river. Then each stroke brings it deeper: fast at first, and then it stays.
    private static float TooHigh(float done)
    {
        if (done < Coming)
        {
            return Mathf.Lerp(FromAbove, OnBed, Mathf.SmoothStep(0, 1, done / Coming));
        }
        var strokes = (done - Coming) / (1 - Coming) * Strokes;
        return OnBed * (1 - ((Mathf.Floor(strokes) + Mathf.SmoothStep(0, 0.35f, strokes - Mathf.Floor(strokes))) / Strokes));
    }

    private void Paint(MeshInstance3D part, float shown)
    {
        part.Visible = shown > 0;
        part.MaterialOverride = shown < 1 ? _paints.Fading : _paints.Solid;
        part.SetInstanceShaderParameter("shown", Mathf.Clamp(shown, 0, 1));
        part.SetInstanceShaderParameter("built", 1000f);
        part.SetInstanceShaderParameter("glow", _glow);
    }

    private ArrayMesh Whole()
    {
        var weld = new DeckPieces.Weld(_pieces, Place);
        foreach (var piece in _work.Pieces)
        {
            Put(weld, piece);
        }
        weld.Stand("Heads", 0, 1);
        return weld.Build();
    }

    private ArrayMesh Mesh(DeckPiece piece, float until = float.MaxValue)
    {
        var weld = new DeckPieces.Weld(_pieces, Place);
        Put(weld, piece, until);
        return weld.Build();
    }

    private void Put(DeckPieces.Weld weld, DeckPiece piece, float until = float.MaxValue)
    {
        var (part, span, from, to) = piece;
        var number = span + Building.Column + Building.Row;
        var isRamp = _work.IsRamp(span);
        var length = isRamp ? RampLength : SpanLength;

        // The model of a ramp begins on the bank.
        var (start, end) = _work.IsLast(span) ? (to, from) : (from, to);
        switch (part)
        {
            case DeckPart.Piles or DeckPart.Cap:
                weld.Stand(_pieces.Pick($"{part}", number), to, 1);
                break;
            case DeckPart.Beams:
                weld.Lay("Beams", from, to, SpanLength);
                break;
            case DeckPart.Floor:
                weld.Lay(isRamp ? "RampFloor" : _pieces.Pick("Floor", number), start, end, length, until);
                break;
            default:
                weld.Lay(isRamp ? "RampRail" : _pieces.Pick("Rail", number), start, end, length);
                if (_work.IsLast(span))
                {
                    weld.Stand("Heads", to, -1);
                }
                break;
        }
    }

    // The river makes foam at the piles that stand in it.
    private void Stir()
    {
        List<Vector2> places = [];
        foreach (var piece in _work.Pieces.Where(piece => piece.Part == DeckPart.Piles && _work.Done(piece, _shown) > Coming))
        {
            foreach (var side in (int[])[-1, 1])
            {
                var post = World(side * Side, piece.To);
                var (water, top) = (_land.WaterAt(post.X, post.Y), _land.FloorOf(Building, post.X, post.Y) + Top);
                var at = World(side * (Side + (Foot * (top - water) / (Top + Deep))), piece.To);
                if (_land.DepthAt(at.X, at.Y) > 0)
                {
                    places.Add(at);
                }
            }
        }
        _land.StirAt(this, places);
    }

    // From the bridge to this node.
    private Vector3 Place(float lateral, float along, float high)
    {
        var at = World(lateral, along);
        return new Vector3(at.X, _land.FloorOf(Building, at.X, at.Y) + high, at.Y) - Position;
    }

    private Transform3D Facing(Vector2 way, Vector2 at) => new(new Basis(Vector3.Up, Mathf.Atan2(way.X, way.Y)), new(at.X, StandAt(at), at.Y));
}
