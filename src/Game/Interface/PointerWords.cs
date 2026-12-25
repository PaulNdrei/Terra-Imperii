using Godot;
using Terra.Game.Play;
using Terra.Play.Build;
using Terra.Play.Diplomacy;
using Terra.Play.Goods;
using Terra.Play.Orders;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Terrain;
using Terra.Sim.Wilds;

namespace Terra.Game.Interface;

/// <summary>
/// The words near the pointer: the box of a selection, if a building fits and what it costs, and the short answers
/// that rise from the ground after an order.
/// </summary>
internal sealed partial class PointerWords : Control
{
    private const float AnswerSeconds = 1.5f;
    private const float MostWide = 290;
    private const float RefusalSeconds = 3.2f;

    private readonly PlayState _play;
    private readonly Controls _controls;
    private readonly Placer _placer;
    private readonly Func<Vector2, float> _height;
    private readonly MarblePlate _plate = Style.Quiet(new MarblePlate(12) { Visible = false });
    private readonly Label _title = Style.Text("", Style.Name, Style.TerracottaDark, true);
    private readonly Label _state = Style.Text("", Style.Body);
    private readonly Label _ground = Style.Text("", Style.Body);
    private readonly Label _left = Style.Text("", Style.Small, Style.SoftInk);
    private readonly GoodTable _price;
    private readonly Label _wait = Style.Text("", Style.Small, Style.SoftInk);
    private readonly Label _help = Style.Text("", Style.Small, Style.SoftInk);
    private readonly List<(PanelContainer Plate, Vector2 Place, float Age, float Life)> _answers = [];

    private Draft? _counted;
    private (int, long, string) _foretold;
    private int _trees;
    private string? _water;

    public PointerWords(PlayState play, IconStudio studio, Controls controls, Placer placer, Func<Vector2, float> height)
    {
        (_play, _controls, _placer, _height) = (play, controls, placer, height);
        _price = new(studio, MostWide);
        Style.Quiet(this);
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _plate.AddChild(Style.Column(1, _title, _state, _ground, _left, _price, _wait, _help));
        AddChild(_plate);
        play.Answered += Rise;
    }

    public PointerWords()
        : this(null!, null!, null!, null!, _ => 0)
    {
    }

    /// <summary>The page over the city, or null. A key can open it below a mouse that stands still.</summary>
    public MarblePlate? Cover { get; set; }

    private Texts Texts => _play.Texts;

    public override void _Process(double delta)
    {
        QueueRedraw();
        _plate.IsOpen = _controls.IsOverWorld && Cover?.GetGlobalRect().HasPoint(_controls.Mouse) != true && Fill();
        if (_plate.IsOpen)
        {
            _plate.ResetSize();
            _plate.Position = Style.Inside(_controls.Mouse + new Vector2(26, 24), _plate.Size, Size);
        }
        Rising((float)delta);
    }

    public override void _Draw()
    {
        if (_controls.Box is { } box)
        {
            DrawRect(box, new Color(Marks.Selected, 0.14f));
            DrawRect(box.Grow(1), new Color(Style.Ink, 0.5f), false, 1);
            DrawRect(box, new Color("ffedb0"), false, 1.6f);
        }
    }

    private bool Fill()
    {
        (_ground.Text, _left.Text) = ("", "");
        switch (_play.Mode)
        {
            case Mode.GivingWork:
                (_title.Text, _state.Text, _wait.Text, _help.Text) = (Texts["command.GiveWork"], Texts["work.pick"], "", Texts["work.help"]);
                _price.Set([]);
                _state.AddThemeColorOverride("font_color", Style.Ink);
                break;
            case Mode.Attacking:
                (_title.Text, _state.Text, _wait.Text, _help.Text) = (Texts["command.Attack"], Texts["attack.pick"], "", Texts["attack.help"]);
                _price.Set([]);
                _state.AddThemeColorOverride("font_color", Style.Ink);
                break;
            case Mode.Placing when _placer.Draft is { } draft:
                Describe(draft);
                break;
            case Mode.Normal when _play.World.Has<Wild>(new(_controls.Aim.Target)):
                Foretell(_controls.Aim.Target);
                break;
            default:
                _foretold = default;
                return false;
        }
        _price.Visible = _play.Mode == Mode.Placing;
        foreach (var line in (Label[])[_wait, _ground, _left])
        {
            line.Visible = line.Text.Length > 0;
        }
        return true;
    }

    // A bush looks like the other plants, so it says what it is, and where the goods go before anybody clicks.
    private void Foretell(int source)
    {
        var now = (source, _play.World.Now, string.Join(',', _play.Selection.Items));
        if (now == _foretold)
        {
            return;
        }
        _foretold = now;
        var response = _play.SmartClick.At(_play.Selection.Active(_play.World), source, _play.World.Get<Position>(new(source)));
        _title.Text = Texts[$"wild.{_play.World.Get<Wild>(new(source)).Type}"];
        _state.Text = response is null ? WildWords.State(_play.World, Texts, source) : Texts[response.Text];
        _state.AddThemeColorOverride("font_color", response?.Answer == Answer.No ? Style.Bad : Style.Ink);
        (_wait.Text, _help.Text) = ("", response is null ? Texts["order.gather.select"] : response.Answer == Answer.No ? "" : Texts["order.gather.help"]);
        _price.Set([]);
    }

    private void Describe(Draft draft)
    {
        var type = draft.Building.Type;
        if (draft != _counted)
        {
            (_counted, _trees) = (draft, draft.Trees(_play.World));
            _water = draft.Fits && draft.Building.Role == Role.Farm ? WaterWords.OfField(_play.World, Texts, draft.Cells) : null;
        }
        var name = BuildingWords.Name(_play.World, Texts, draft.Building);
        _title.Text = draft.Fits && draft.Building.Kind.Deck is not null ? Texts["place.long", name, draft.Building.Length * Terra.Sim.Terrain.Land.CellSize / 1000] : name;
        _state.Text = !draft.Fits ? Texts[Response.KeyOf(draft.Reason)]
            : _placer.HasNoWay ? Texts["place.no-way"]
            : _placer.Host is { } city ? Texts["place.foreign", RelationWords.Name(_play.World, city)]
            : draft.Bad.Count > 0 ? Texts["place.partly", draft.Bad.Count]
            : Placer.HasDrag(type) && !_placer.IsDragging ? Texts[$"shape.{type}"]
            : _trees > 0 ? Texts["place.trees", _trees]
            : Texts["place.fits"];
        _state.AddThemeColorOverride("font_color", !draft.Fits ? Style.Bad : _placer.Host is null && !_placer.HasNoWay ? Style.Good : Style.Care);
        _ground.Text = draft.Fits ? DigWords.Ground(_play.World, Texts, draft.Building) ?? "" : "";
        _left.Text = draft.Fits ? DigWords.Left(_play.World, Texts, draft.Building) ?? "" : "";

        // The price of this plan, because a longer bridge needs more.
        var cost = draft.Building.Kind.Cost.Times(Math.Max(1, draft.Copies));
        var missing = BuildMenu.Missing(_play.World, cost);
        var work = _play.Work.Of(_play.World, draft);
        _price.Set([GoodLines.Costs(Texts, cost, missing, work: draft.Copies == 0 || (work is null && (!draft.Fits || _placer.HasNoWay)) ? "" : WorkWords.About(Texts, work))]);
        var parts = WorkWords.Parts(Texts, work);
        _wait.Text = string.Join('\n', new[] { parts, missing.Total > 0 ? Texts["missing.wait"] : "" }.Where(text => text.Length > 0));
        _help.Text = (_water is null ? "" : $"{_water}\n") + Texts[Placer.HasDrag(type) ? "place.help-drag" : "place.help"];
    }

    // A small plate that rises from the place of the order.
    private void Rise(Answer answer, string text, Vector2 place)
    {
        var isNo = answer == Answer.No;
        var plate = Style.Quiet(new PanelContainer());
        var box = Style.Box(isNo ? new Color("fbe9df") : new Color(Style.Marble, 0.94f), isNo ? Style.Bad : new Color(Style.BronzeDark, 0.55f));
        box.SetContentMarginAll(4);
        box.ContentMarginLeft = box.ContentMarginRight = 10;
        plate.AddThemeStyleboxOverride("panel", box);
        var sign = answer switch { Answer.No => Sign.Warning, Answer.Go => Sign.Center, Answer.Carry => Sign.PutDown, Answer.Fight => Sign.Attack, Answer.Guard => Sign.Hold, _ => Sign.Build };
        plate.AddChild(Style.Row(6, new Glyph(sign, 17, isNo ? Style.Bad : Style.Good), Style.Text(Texts[text], Style.Body, isNo ? Style.Bad : Style.Ink)));
        AddChild(plate);

        // A new answer replaces an old one, because the player reads only the last one.
        foreach (var (old, _, _, _) in _answers)
        {
            old.QueueFree();
        }
        _answers.Clear();
        _answers.Add((plate, place, 0, isNo ? RefusalSeconds : AnswerSeconds));
    }

    private void Rising(float step)
    {
        var camera = GetViewport().GetCamera3D();
        for (var i = _answers.Count - 1; i >= 0; i--)
        {
            var (plate, place, age, life) = _answers[i];
            age += step;
            if (age > life)
            {
                plate.QueueFree();
                _answers.RemoveAt(i);
                continue;
            }
            _answers[i] = (plate, place, age, life);
            var at = new Vector3(place.X, _height(place) + 0.5f, place.Y);
            plate.Visible = !camera.IsPositionBehind(at);
            var pixel = camera.UnprojectPosition(at) - new Vector2(plate.Size.X / 2, 58 + (14 * Mathf.Min(1, age / 0.25f)));
            plate.Position = Style.Inside(pixel, plate.Size, Size, 60).Round();
            plate.Modulate = new Color(1, 1, 1, Mathf.Min(Mathf.Min(1, age / 0.12f), (life - age) / 0.4f));
        }
    }
}
