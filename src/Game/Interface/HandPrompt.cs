using Godot;
using Terra.Game.Play;
using Terra.Play.Direct;
using Terra.Play.Fights;
using Terra.Play.Keys;
using Terra.Play.Words;
using Terra.Sim.Actions;

namespace Terra.Game.Interface;

/// <summary>
/// The words for a body that the player leads: what the key of the work does now, why it does nothing, and how far the work is.
/// </summary>
internal sealed partial class HandPrompt : Control
{
    private const float FromBelow = 104;
    private const float BarWidth = 220;

    private readonly PlayState _play;
    private readonly DirectControl _direct;
    private readonly MarblePlate _plate = new(false, 9, 11);
    private readonly Label _key = Style.Text("", 17, Style.Marble, true);
    private readonly PanelContainer _keyBox = new();
    private readonly Label _main = Style.Text("", 18, Style.Ink, true);
    private readonly Label _why = Style.Text("", 14, Style.SoftInk);
    private readonly Label _tip = Style.Text("", 15, Style.TerracottaDark);
    private readonly Label _more = Style.Text("", 13, Style.SoftInk);
    private readonly Label _help = Style.Text("", 14, Style.Marble);
    private readonly HBoxContainer _needs = Style.Row(12);
    private readonly NeedLine _health = new(Sign.Trust);
    private readonly NeedLine _breath = new(Sign.Breath);
    private readonly HBoxContainer _fight;
    private string _shownNeeds = "";
    private float? _progress;
    private float _sinceStart;

    public HandPrompt(PlayState play, DirectControl direct)
    {
        (_play, _direct) = (play, direct);
        Style.Quiet(this);
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var box = Style.Box(Style.Terracotta, Style.BronzeDark, 4, 1);
        (box.ContentMarginLeft, box.ContentMarginRight) = (9, 9);
        _keyBox.AddThemeStyleboxOverride("panel", box);
        _keyBox.AddChild(_key);
        _keyBox.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        foreach (var label in (Label[])[_why, _tip, _more, _help])
        {
            label.HorizontalAlignment = HorizontalAlignment.Center;
        }
        var row = Style.Row(9, Style.Quiet(_keyBox), _main);
        row.Alignment = BoxContainer.AlignmentMode.Center;
        _fight = Style.Row(18, Style.Row(5, Style.Text(play?.Texts["hand.health"] ?? "", 13, Style.SoftInk), _health), Style.Row(5, Style.Text(play?.Texts["hand.breath"] ?? "", 13, Style.SoftInk), _breath));
        _fight.Alignment = BoxContainer.AlignmentMode.Center;
        _plate.AddChild(Style.Column(2, row, _why, _tip, _more, Style.Quiet(_fight), Style.Quiet(_needs)));
        _needs.Alignment = BoxContainer.AlignmentMode.Center;
        AddChild(Style.Quiet(_plate));
        _help.AddThemeColorOverride("font_outline_color", new Color(Style.Ink, 0.85f));
        _help.AddThemeConstantOverride("outline_size", 6);
        AddChild(_help);
        Visible = false;
    }

    public HandPrompt()
        : this(null!, null!)
    {
    }

    public override void _Process(double delta)
    {
        var isLeading = _play.Mode == Mode.Leading;
        _sinceStart = isLeading ? _sinceStart + (float)delta : 0;
        Visible = isLeading && _sinceStart > 0.5f;
        if (!Visible)
        {
            return;
        }
        var texts = _play.Texts;
        var hand = _direct.Hand;
        var fight = _direct.IsInFight && _direct.Progress is null ? _direct.FightHand : null;
        _fight.Visible = fight is not null;
        if (fight is not null)
        {
            ShowFight(texts, fight);
            return;
        }
        _progress = _direct.Progress;
        var pick = _direct.Pick;
        var isBusy = _progress is not null;
        _key.Text = texts.KeyOf(KeyActions.Work);
        _keyBox.Visible = !isBusy && pick >= 0;
        Say(_main, isBusy ? Busy(texts) : pick >= 0 ? hand.Choices[pick].Text : hand.Why.Length > 0 ? hand.Why : texts["hand.nothing"]);
        Say(_why, isBusy || pick < 0 ? "" : hand.Why);
        Say(_tip, isBusy ? "" : hand.Tip);
        var others = isBusy ? [] : hand.Choices.Where((_, i) => i != pick).Select(choice => choice.Text).Take(3).ToArray();
        Say(_more, others.Length > 0 ? texts["hand.more", string.Join(" · ", others)] : "");
        ShowNeeds();
        Say(_help, texts["control.help"]);
        Place();
    }

    // In a fight, only the blow, the health and the breath matter.
    private void ShowFight(Texts texts, FightHand fight)
    {
        (_progress, _key.Text, _keyBox.Visible) = (null, texts["hand.mouse"], true);
        Say(_main, texts[fight.HasSling ? "hand.throw" : "hand.fight"]);
        foreach (var label in (Label[])[_why, _tip, _more])
        {
            Say(label, "");
        }
        var health = FightWords.Health(_play.World, _direct.Person) / 1000f;
        _health.Set(health, health < 0.5f ? Level.Bad : health < 0.8f ? Level.Low : Level.Good);
        _breath.Set(fight.Breath, fight.Breath < 0.25f ? Level.Bad : fight.Breath < 0.5f ? Level.Low : Level.Good);
        ShowNeeds();
        Say(_help, texts[fight.HasSling ? "control.sling" : "control.fight"]);
        Place();
    }

    private void Place()
    {
        _plate.ResetSize();
        _plate.Position = new((Size.X - _plate.Size.X) / 2, Size.Y - _plate.Size.Y - FromBelow);
        _help.ResetSize();
        _help.Position = new((Size.X - _help.Size.X) / 2, Size.Y - _help.Size.Y - 58);
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (_direct.IsFirstPerson)
        {
            DrawCircle(Size / 2, 3.4f, new Color(Style.Ink, 0.5f), true, -1, true);
            DrawCircle(Size / 2, 2.1f, new Color(Style.Marble, 0.95f), true, -1, true);
        }
        if (_progress is { } share)
        {
            var bar = new Rect2((Size.X - BarWidth) / 2, Size.Y - FromBelow + 5, BarWidth, 8);
            DrawStyleBox(Style.Box(new Color(Style.Ink, 0.6f), Style.BronzeDark, 4), bar);
            DrawStyleBox(Style.Box(Style.BronzeLight, Style.Bronze, 4), bar with { Size = new(Mathf.Max(8, BarWidth * share), 8) });
        }
    }

    // To sleep is no work, so it has its own words.
    private string Busy(Texts texts)
    {
        var key = _play.World.TryGet<Doing>(new(_direct.Person), out var doing) ? $"hand.busy.{doing.Act.Deed}" : "";
        return texts[texts.Has(key) ? key : "hand.busy"];
    }

    // The body only asks. The player decides, so nothing blinks and nothing sounds.
    private void ShowNeeds()
    {
        var needs = NeedWords.Urgent(_play.World, _direct.Person);
        var shown = string.Join(' ', needs.Select(need => $"{need.Name}{need.Share <= 0}"));
        if (shown == _shownNeeds)
        {
            return;
        }
        _shownNeeds = shown;
        Style.Clear(_needs);
        foreach (var need in needs)
        {
            var color = Style.Of(need.Share <= 0 ? Level.Bad : Level.Low);
            _needs.AddChild(Style.Row(5, new Glyph(Enum.Parse<Sign>(need.Name), 18, color), Style.Text(_play.Texts[$"hand.need.{need.Name}"], 14, Style.Ink)));
        }
        _needs.Visible = needs.Count > 0;
    }

    private static void Say(Label label, string text)
    {
        label.Text = text;
        label.Visible = text.Length > 0;
    }
}
