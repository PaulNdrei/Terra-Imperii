using Godot;
using Terra.Game.Play;
using Terra.Play.Words;

namespace Terra.Game.Interface;

/// <summary>The first hints on the left, and the calm warnings on the right.</summary>
internal sealed partial class SideNotes : Control
{
    private const float HintWidth = 270;
    private const float Top = 62;

    private readonly PlayState _play;
    private readonly MarblePlate _hint = new(false, 12, 8);
    private readonly VBoxContainer _notices = Style.Column(6);
    private readonly Label _said = Style.Text("", 17, Style.Marble, true);
    private int _shownHint = -2;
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
        if (_play.Clock.IsPaused && _said.Text.Length == 0)
        {
            _fade?.Kill();
            _said.Modulate = Colors.White;
            _said.Text = Texts["paused"];
        }
        else if (!_play.Clock.IsPaused && _said.Text == Texts["paused"])
        {
            _said.Text = "";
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

    private void ShowHint()
    {
        if (_play.Hints.Current == _shownHint)
        {
            return;
        }
        _shownHint = _play.Hints.Current;
        if (_play.Hints.Key is not { } key)
        {
            var leaves = _hint.CreateTween();
            leaves.TweenProperty(_hint, "modulate:a", 0f, 0.5f);
            leaves.TweenCallback(Callable.From(() => _hint.Visible = false));
            return;
        }
        Style.Clear(_hint);
        var dots = new HintDots(_shownHint);
        var skip = new SlotButton(20, "", _play.Hints.Skip, sign: Sign.Close) { Tip = () => new(Texts["hint.skip"]) };
        var title = Style.Text(Texts["hint.title"], 16, Style.TerracottaDark, true);
        title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _hint.AddChild(Style.Column(7, Style.Row(8, title, dots, skip), Style.Paragraph(Texts[key], HintWidth, 15)));
        _hint.Visible = true;
        _hint.ResetSize();
        _hint.Position = new(14, Top);
        _hint.Modulate = new Color(1, 1, 1, 0);
        _hint.CreateTween().TweenProperty(_hint, "modulate:a", 1f, 0.35f);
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
                _notices.AddChild(new NoticePlate(notice.Text, () =>
                {
                    _play.Selection.Set([notice.Target]);
                    _play.GoTo([notice.Target]);
                }));
            }
        }
        _notices.ResetSize();
        _notices.Position = new(Size.X - _notices.Size.X - 14, Top);
    }
}

/// <summary>One dot for each hint. The full ones are done.</summary>
internal sealed partial class HintDots : Control
{
    private readonly int _now;

    public HintDots()
        : this(0)
    {
    }

    public HintDots(int now)
    {
        _now = now;
        CustomMinimumSize = new(Hints.Steps.Count * 12, 12);
        MouseFilter = MouseFilterEnum.Ignore;
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
    }

    public override void _Draw()
    {
        for (var i = 0; i < Hints.Steps.Count; i++)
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
