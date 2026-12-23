using Godot;
using Terra.Game.Audio;
using Terra.Game.Play;
using Terra.Play.Words;

namespace Terra.Game.Interface;

/// <summary>The first hints and the next goal on the left, and the calm warnings on the right.</summary>
internal sealed partial class SideNotes : Control
{
    private const float HintWidth = 270;
    private const float Top = 62;

    private readonly PlayState _play;
    private readonly MarblePlate _hint = new(false, 12, 8);
    private readonly VBoxContainer _notices = Style.Column(6);
    private readonly Label _said = Style.Text("", 17, Style.Marble, true);
    private string? _shownHint;
    private int _goal = -1;
    private string _shownNotices = "";
    private Tween? _fade;

    public SideNotes(PlayState play)
    {
        _play = play;
        Style.Quiet(this);
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(_hint);
        AddChild(_notices);
        _hint.Visible = false;
        _said.AddThemeColorOverride("font_outline_color", new Color(Style.Ink, 0.85f));
        _said.AddThemeConstantOverride("outline_size", 7);
        _said.HorizontalAlignment = HorizontalAlignment.Center;
        AddChild(_said);
        play.Said += Say;
    }

    public SideNotes()
        : this(null!)
    {
    }

    private Texts Texts => _play.Texts;

    public void Refresh()
    {
        ShowHint();
        ShowNotices();
        _notices.Visible = _play.Mode != Mode.Leading;
        _hint.Visible = _play.Mode != Mode.Leading && _shownHint?.Length > 0;
        if (_play.Problem is { } problem)
        {
            _fade?.Kill();
            (_said.Text, _said.Modulate) = (problem, Colors.White);
        }
        else if (_play.Clock.IsPaused && _said.Text.Length == 0)
        {
            _fade?.Kill();
            _said.Modulate = Colors.White;
            _said.Text = _play.PausedWords;
        }
        else if (!_play.Clock.IsPaused && _said.Text == _play.PausedWords)
        {
            (_said.Text, _play.PausedWords) = ("", Texts["paused"]);
        }
        _said.ResetSize();
        _said.Position = new((Size.X - _said.Size.X) / 2, Top + 4);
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

    // The hints come first. After them, the same plate shows the next goal.
    private void ShowHint()
    {
        var (title, words, at, count, stop) = _play.Hints.Key is { } key
            ? ("hint.title", Texts[key], _play.Hints.Current, Hints.Steps.Count, (Action)_play.Hints.Skip)
            : NextGoal();
        if (words == _shownHint)
        {
            return;
        }
        var isFirst = _shownHint is null;
        _shownHint = words;
        if (words.Length == 0)
        {
            var leaves = _hint.CreateTween();
            leaves.TweenInterval(isFirst ? 0 : 0.01);
            leaves.TweenProperty(_hint, "modulate:a", 0f, 0.5f);
            leaves.TweenCallback(Callable.From(() => _hint.Visible = _shownHint!.Length > 0));
            return;
        }
        Style.Clear(_hint);
        var skip = new SlotButton(20, "", stop, sign: Sign.Close) { Tip = () => new(Texts["hint.skip"]) };
        var name = Style.Text(Texts[title], 16, Style.TerracottaDark, true);
        name.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _hint.AddChild(Style.Column(7, Style.Row(8, name, new HintDots(at, count), skip), Style.Paragraph(words, HintWidth, 15)));
        _hint.Visible = true;
        _hint.ResetSize();
        _hint.Position = new(14, Top);
        _hint.Modulate = new Color(1, 1, 1, 0);
        _hint.CreateTween().TweenProperty(_hint, "modulate:a", 1f, 0.35f);
    }

    private (string Title, string Words, int At, int Count, Action Stop) NextGoal()
    {
        var goal = _play.HasGoals ? Goals.Current(_play.World) : -1;
        if (_goal >= 0 && goal != _goal && _play.HasGoals && Goals.IsDone(_play.World, _goal))
        {
            Say(Texts[goal < 0 ? "goal.all" : "goal.done", Texts[$"building.{Goals.Steps[_goal].Type}"]]);
            Sounds.Play(Sound.HornGoodNews);
        }
        _goal = goal;
        return ("goal.title", goal < 0 ? "" : Goals.Words(_play.World, Texts, goal), goal, Goals.Steps.Count, () => _play.HasGoals = false);
    }

    private void ShowNotices()
    {
        var notices = CityWords.Notices(_play.World, Texts);
        var now = string.Join('\n', notices.Select(notice => notice.Text));
        if (now != _shownNotices)
        {
            _shownNotices = now;
            Style.Clear(_notices);
            foreach (var notice in notices)
            {
                _notices.AddChild(new NoticePlate(notice.Text, () => _play.Help(notice)));
            }
        }
        _notices.ResetSize();
        _notices.Position = new(Size.X - _notices.Size.X - 14, Top);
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

/// <summary>One warning. A click goes to its thing.</summary>
internal sealed partial class NoticePlate : PanelContainer
{
    private readonly Action _press;

    public NoticePlate()
        : this("", () => { })
    {
    }

    public NoticePlate(string text, Action press)
    {
        _press = press;
        var box = Style.Box(new Color(Style.Marble, 0.93f), Style.Bronze, 6, 1);
        box.SetContentMarginAll(6);
        box.ContentMarginLeft = box.ContentMarginRight = 10;
        AddThemeStyleboxOverride("panel", box);
        SizeFlagsHorizontal = SizeFlags.ShrinkEnd;
        MouseDefaultCursorShape = CursorShape.PointingHand;
        AddChild(Style.Row(7, new Glyph(Sign.Warning, 17, Style.Bronze), Style.Text(text, 14)));
    }

    public override void _GuiInput(InputEvent @event)
    {
        if (@event is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: false })
        {
            _press();
        }
        if (@event is InputEventMouseButton)
        {
            AcceptEvent();
        }
    }
}
