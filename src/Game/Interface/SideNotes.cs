using Godot;
using Terra.Game.Audio;
using Terra.Game.Play;
using Terra.Game.Shell;
using Terra.Play.Words;
using Terra.Sim.Notices;
using Notice = Terra.Play.Words.Notice;

namespace Terra.Game.Interface;

/// <summary>The first hints, the next goal and then the wishes on the left, and the calm warnings on the right.</summary>
internal sealed partial class SideNotes : Control
{
    private const float HintWidth = 270;
    private const float NoticeWidth = 262;
    private const float Top = 62;

    private readonly PlayState _play;
    private readonly MarblePlate _hint = new(false, 12, 8);
    private readonly WishPlate _wishes;
    private readonly SlotButton _open;
    private readonly VBoxContainer _notices = Style.Column(6);
    private readonly Label _said = Style.Text("", 17, Style.Marble, true);
    private string? _shownHint;
    private string _shownPause = "";
    private readonly GoalList _goals = new();
    private readonly NoticeList _list = new();
    private Label? _words;
    private SeasonBar? _progress;
    private readonly List<NoticePlate> _plates = [];
    private readonly Label _more = Style.Text("", 13, Style.Marble);
    private string[] _hidden = [];
    private HashSet<string> _dangers = [];
    private Tween? _fade;

    public SideNotes(PlayState play, IconStudio studio)
    {
        _play = play;
        _wishes = new(play, studio) { Position = new(14, Top) };
        _open = new(30, "", () => play.HasGoals = true, sign: Sign.Wish)
        {
            Name = "WishOpen",
            Position = new(14, Top),
            Tip = () => new(Texts["wish.open"], Texts["wish.open.help"]),
        };
        Style.Quiet(this);
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(_hint);
        AddChild(_wishes);
        AddChild(_open);
        AddChild(_notices);
        _more.HorizontalAlignment = HorizontalAlignment.Right;
        _more.AddThemeColorOverride("font_outline_color", new Color(Style.Ink, 0.85f));
        _more.AddThemeConstantOverride("outline_size", 5);
        _notices.AddChild(TipLayer.For(_more, () => new(Texts["notice.more", _hidden.Length], string.Join('\n', _hidden))));
        _hint.Visible = false;
        _said.AddThemeColorOverride("font_outline_color", new Color(Style.Ink, 0.85f));
        _said.AddThemeConstantOverride("outline_size", 7);
        _said.HorizontalAlignment = HorizontalAlignment.Center;
        AddChild(_said);
        play.Said += Say;
    }

    public SideNotes()
        : this(null!, null!)
    {
    }

    private Texts Texts => _play.Texts;

    // A led body stands still in a pause, so the words must not promise orders.
    private string PauseText => Texts[_play.Mode == Mode.Leading ? "paused.leading" : _play.PausedWords];

    private bool IsPauseText => _said.Text.Length > 0 && _said.Text == _shownPause;

    public void Refresh()
    {
        ShowHint();
        ShowNotices();
        _notices.Visible = _play.Mode != Mode.Leading;
        // The pages of the neighbor and of the city take the left side.
        var hasRoom = _play.Mode != Mode.Leading && !_play.IsPageOpen;
        _hint.Visible = hasRoom && _shownHint?.Length > 0;
        _wishes.Refresh(_play.Hints.Key is null && _play.HasGoals && _goals.Current < 0, hasRoom);

        // A closed plate leaves a small button, so the choice is not for ever.
        _open.Visible = hasRoom && _play.Hints.Key is null && !_play.HasGoals;
        if (_play.Problem is { } problem)
        {
            _fade?.Kill();
            (_said.Text, _said.Modulate) = (problem, Colors.White);
        }
        else if (_play.Clock.IsPaused && (_said.Text.Length == 0 || (IsPauseText && _said.Text != PauseText)))
        {
            _fade?.Kill();
            _said.Modulate = Colors.White;
            _said.Text = _shownPause = PauseText;
        }
        else if (!_play.Clock.IsPaused && IsPauseText)
        {
            (_said.Text, _play.PausedWords) = ("", "paused");
        }
        _said.ResetSize();
        _said.Position = new((Size.X - _said.Size.X) / 2, Mathf.Max(Top, TopBar.End + 8) + 4);
    }

    /// <summary>Shows some words in the middle for a moment.</summary>
    public void Say(string text)
    {
        _fade?.Kill();
        _said.Text = text;
        _said.Modulate = Colors.White;
        _fade = CreateTween();
        _fade.TweenInterval(2.2);
        _fade.TweenProperty(_said, "modulate:a", 0f, 0.6f);
        _fade.TweenCallback(Callable.From(() => _said.Text = ""));
    }

    // The hints come first. After them, the same plate shows the next goal. The plate is new only for a new step, so a
    // number that grows does not make it blink.
    private void ShowHint()
    {
        var step = _play.Hints.Key is { } key ? new Step("hint.title", Texts[key], _play.Hints.Current, Hints.Steps.Count, null) : NextGoal();
        var name = step is null ? "" : $"{step.Title}{step.At}";
        if (step is not null && name == _shownHint && _words is not null && _progress is not null)
        {
            _words.Text = step.Words;
            _progress.Share = step.Share ?? 0;
            _hint.ResetSize();
        }
        if (name == _shownHint)
        {
            return;
        }
        _shownHint = name;
        if (step is null)
        {
            var leaves = _hint.CreateTween();
            leaves.TweenProperty(_hint, "modulate:a", 0f, 0.5f);
            leaves.TweenCallback(Callable.From(() => _hint.Visible = _shownHint!.Length > 0));
            return;
        }
        Style.Clear(_hint);
        var skip = new SlotButton(20, "", step.Title == "hint.title" ? _play.Hints.Skip : () => _play.HasGoals = false, sign: Sign.Close)
        {
            Name = step.Title == "hint.title" ? "HintSkip" : "GoalClose",
            Tip = () => new(Texts[step.Title == "hint.title" ? "hint.skip" : "wish.close"]),
        };
        var title = Style.Text(Texts[step.Title], 16, Style.TerracottaDark, true);
        title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _words = Style.Paragraph(step.Words, HintWidth, 15);
        _progress = new SeasonBar { Share = step.Share ?? 0, Visible = step.Share is not null };
        _hint.AddChild(Style.Column(7, Style.Row(8, title, new HintDots(step.Done ?? step.At, step.Count), skip), _words, _progress));
        _hint.Visible = true;
        _hint.ResetSize();
        _hint.Position = new(14, Top);
        _hint.Modulate = new Color(1, 1, 1, 0);
        _hint.CreateTween().TweenProperty(_hint, "modulate:a", 1f, 0.35f);
    }

    private Step? NextGoal()
    {
        if (!_play.HasGoals)
        {
            return null;
        }
        var reached = _goals.Update(_play.World);
        if (reached >= 0)
        {
            Say(Texts[_goals.Current < 0 ? "goal.all" : "goal.done", Goals.Name(_play.World, Texts, reached)]);
            Sounds.Play(CityLook.GoodNews);
        }
        if (_goals.Current is not (>= 0 and var goal))
        {
            return null;
        }
        float? share = Goals.IsWood(_play.World, goal) || Goals.Steps(_play.World)[goal].Count > 1 ? Goals.Share(_play.World, goal) : null;
        return new("goal.title", Goals.Words(_play.World, Texts, goal), goal, Goals.Steps(_play.World).Count, share, _goals.Done);
    }

    private sealed record Step(string Title, string Words, int At, int Count, float? Share, int? Done = null);

    // A plate changes its words in place, so a number that counts down does not make the others jump.
    private void ShowNotices()
    {
        // In summer, the goal of the wood already says it, with a bar.
        var hasWoodGoal = _shownHint?.StartsWith("goal.title", StringComparison.Ordinal) == true && _goals.Current >= 0 && Goals.IsWood(_play.World, _goals.Current);
        Notice[] all = [.. _list.Update(_play.World, Texts)
            .Where(notice => !(hasWoodGoal && notice.Severity == Severity.Info && notice.Key == "notice.LittleFuel"))];
        var shown = all.Take(CityWords.MostNotices).ToArray();
        while (_plates.Count < shown.Length)
        {
            var plate = new NoticePlate(NoticeWidth, _play.Help) { Name = $"Notice{_plates.Count}" };
            _plates.Add(plate);
            _notices.AddChild(plate);
            _notices.MoveChild(_more, -1);
        }
        for (var i = 0; i < _plates.Count; i++)
        {
            _plates[i].Show(i < shown.Length ? shown[i] : null);
        }
        _hidden = [.. all.Skip(shown.Length).Select(notice => notice.Text)];
        _more.Visible = _hidden.Length > 0;
        _more.Text = Texts["notice.more", _hidden.Length];
        Warn(all.Where(notice => notice.Severity == Severity.Danger).Select(notice => notice.Key).ToHashSet());
        _notices.ResetSize();
        _notices.Position = new(Size.X - _notices.Size.X - 14, Top);
    }

    // One horn for each new danger, and not again while it goes on.
    private void Warn(HashSet<string> dangers)
    {
        if (!dangers.IsSubsetOf(_dangers))
        {
            Sounds.Play(CityLook.Warning);
        }
        _dangers = dangers;
    }
}

/// <summary>One dot for each hint or goal. The full ones are done.</summary>
internal sealed partial class HintDots : Control
{
    private readonly int _now;
    private readonly int _count;

    public HintDots()
        : this(0, 1)
    {
    }

    public HintDots(int now, int count)
    {
        (_now, _count) = (now, count);
        CustomMinimumSize = new(count * 12, 12);
        MouseFilter = MouseFilterEnum.Ignore;
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
    }

    public override void _Draw()
    {
        for (var i = 0; i < _count; i++)
        {
            var at = new Vector2((i * 12) + 6, Size.Y / 2);
            DrawCircle(at, 4, i < _now ? Style.Good : i == _now ? Style.Terracotta : Style.MarbleShade, true, -1, true);
            DrawArc(at, 4, 0, Mathf.Tau, 20, Style.Bronze, 1, true);
        }
    }
}

/// <summary>
/// One notice. A remark is quiet marble, a warning has an amber sign, and a danger is a red plate with a triangle. A
/// click goes to the place.
/// </summary>
internal sealed partial class NoticePlate : PanelContainer
{
    private readonly Action<Notice> _press;
    private readonly Glyph _sign = new(Sign.News, 18);
    private readonly Label _text;
    private Notice? _notice;

    public NoticePlate()
        : this(100, _ => { })
    {
    }

    public NoticePlate(float width, Action<Notice> press)
    {
        _press = press;
        _text = Style.Paragraph("", width, 14);
        MouseDefaultCursorShape = CursorShape.PointingHand;
        AddChild(Style.Row(8, _sign, _text));
        Visible = false;
    }

    public void Show(Notice? notice)
    {
        Visible = notice is not null;
        if (notice is null || notice == _notice)
        {
            _notice = notice;
            return;
        }
        var isNew = _notice is null || (_notice.Key, _notice.Target, _notice.Severity) != (notice.Key, notice.Target, notice.Severity);
        _notice = notice;
        _text.Text = notice.Text;
        if (!isNew)
        {
            return;
        }
        var isDanger = notice.Severity == Severity.Danger;
        var (fill, border) = isDanger ? (new Color("9e3320"), new Color("5f1a0f"))
            : (new Color(Style.Marble, notice.Severity == Severity.Warning ? 0.96f : 0.86f), Style.Bronze);
        var box = Style.Box(fill, border, 6, isDanger || notice.Severity == Severity.Warning ? 2 : 1);
        box.SetContentMarginAll(6);
        box.ContentMarginLeft = box.ContentMarginRight = 10;
        AddThemeStyleboxOverride("panel", box);
        _text.AddThemeColorOverride("font_color", isDanger ? Style.Marble : Style.Ink);
        (_sign.Sign, _sign.Color) = notice.Severity switch
        {
            Severity.Danger => (Sign.Danger, new Color("ffd9a0")),
            Severity.Warning => (Sign.Warning, Style.Care),
            _ => (Sign.News, Style.Bronze),
        };
        Modulate = new Color(1, 1, 1, 0);
        CreateTween().TweenProperty(this, "modulate:a", 1f, 0.35f);
    }

    public override void _GuiInput(InputEvent @event)
    {
        if (@event is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: false } && _notice is not null)
        {
            _press(_notice);
        }
        if (@event is InputEventMouseButton)
        {
            AcceptEvent();
        }
    }
}
