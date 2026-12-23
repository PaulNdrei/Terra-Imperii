using Godot;
using Terra.Game.Play;
using Terra.Play.Goods;
using Terra.Play.Time;
using Terra.Play.Words;
using Terra.Sim.Citizens;
using Terra.Sim.Goods;

namespace Terra.Game.Interface;

/// <summary>The bar at the top: the goods, the date with the speed, and the people.</summary>
internal sealed partial class TopBar : HBoxContainer
{
    private readonly PlayState _play;
    private readonly Dictionary<Good, Label> _goods = [];
    private readonly Dictionary<Good, int> _before = [];
    private readonly Label _date = Style.Text("", 16, Style.Ink, true);
    private readonly SeasonBar _season = new();
    private readonly Label _people = Style.Text("", 16);
    private readonly Label _free = Style.Text("", 16);
    private readonly Label _idle = Style.Text("", 16);
    private readonly List<SlotButton> _speeds = [];
    private Holding[] _count = [];

    public TopBar(PlayState play, IconStudio studio)
    {
        _play = play;
        Style.Quiet(this);
        AddThemeConstantOverride("separation", 8);
        Alignment = AlignmentMode.Center;
        AddChild(GoodsPlate(studio));
        AddChild(TimePlate());
        AddChild(PeoplePlate());
    }

    private Texts Texts => _play.Texts;

    public void Refresh()
    {
        var world = _play.World;
        _count = CityGoods.Count(world);
        foreach (var (good, label) in _goods)
        {
            var now = _count[(int)good].Total;
            label.Text = $"{now}";
            if (_before.TryGetValue(good, out var before) && before != now)
            {
                Blink(label, now > before);
            }
            _before[good] = now;
        }
        _date.Text = CityWords.Date(Texts, world.Now);
        _season.Share = CityWords.SeasonShare(world.Now);
        _people.Text = $"{world.All<Citizen>().Count}";
        _free.Text = $"{CityWords.Free(world).Count}";
        _idle.Text = $"{CityWords.Idle(world).Count}";
        _speeds[0].IsActive = _play.Clock.IsPaused;
        for (var i = 0; i < GameClock.Speeds.Count; i++)
        {
            _speeds[i + 1].IsActive = !_play.Clock.IsPaused && _play.Clock.Speed == GameClock.Speeds[i];
        }
    }

    private MarblePlate GoodsPlate(IconStudio studio)
    {
        var plate = new MarblePlate(false, 7, 1);
        var row = Style.Row(13);
        foreach (var good in GoodKinds.All)
        {
            var amount = Style.Text("0", 16);
            amount.CustomMinimumSize = new(24, 0);
            _goods[good] = amount;
            row.AddChild(TipLayer.For(Style.Row(3, Picture(studio.Of(good), 27), amount), () => GoodTip(good)));
        }
        plate.AddChild(row);
        return plate;
    }

    private Tip GoodTip(Good good)
    {
        var at = _count[(int)good];
        return new(Capital(Texts[$"good.{good}"]), Texts["goods.where", at.Stored, at.Workshops, at.OnTheGround, at.InHands]);
    }

    private MarblePlate TimePlate()
    {
        var plate = new MarblePlate(false, 5, 2);
        _date.CustomMinimumSize = new(142, 0);
        _date.HorizontalAlignment = HorizontalAlignment.Center;
        var row = Style.Row(4, Style.Column(1, _date, _season));
        row.AddChild(new Control { CustomMinimumSize = new(3, 0), MouseFilter = MouseFilterEnum.Ignore });
        void Add(Sign sign, Action press, Func<Tip> tip)
        {
            var button = new SlotButton(31, "", press, sign: sign) { Tip = tip };
            button.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            _speeds.Add(button);
            row.AddChild(button);
        }
        Add(Sign.Pause, _play.TogglePause, () => new(Texts["speed.pause"], Texts["paused"], Key: Texts["space"]));
        foreach (var (speed, sign) in GameClock.Speeds.Zip((Sign[])[Sign.Slow, Sign.Middle, Sign.Fast]))
        {
            Add(sign, () => _play.SetSpeed(speed), () => new(Texts[$"speed.{speed}"], Texts["speed.help"]));
        }
        plate.AddChild(row);
        return plate;
    }

    private MarblePlate PeoplePlate()
    {
        var plate = new MarblePlate(false, 5, 3);
        var row = Style.Row(12);
        row.AddChild(TipLayer.For(Style.Row(3, new Glyph(Sign.Person, 22, Style.TerracottaDark), _people), () =>
        {
            var world = _play.World;
            var adults = world.All<Citizen>().Count(item => Body.IsAdult(item.Component, world.Now));
            return new(Texts["people"], Texts["people.help", adults, world.All<Citizen>().Count - adults]);
        }));
        row.AddChild(TipLayer.For(Style.Row(3, new Glyph(Sign.Free, 22, Style.TerracottaDark), _free), () => new(Texts["free"], Texts["free.help"])));
        var idle = new SlotButton(31, "", _play.NextIdle, sign: Sign.Idle)
        {
            Tip = () => CityWords.Idle(_play.World).Count is var count and > 0
                ? new(Texts["idle", count], Texts["idle.help"], Key: ".")
                : new(Texts["idle.none"], Key: "."),
        };
        idle.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        row.AddChild(Style.Row(4, idle, _idle));
        plate.AddChild(row);
        return plate;
    }

    /// <summary>A picture that keeps its shape at a small size.</summary>
    public static TextureRect Picture(Texture2D texture, float size) => Style.Quiet(new TextureRect
    {
        Texture = texture,
        CustomMinimumSize = new(size, size),
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
        TextureFilter = TextureFilterEnum.LinearWithMipmaps,
        SizeFlagsVertical = SizeFlags.ShrinkCenter,
    });

    public static string Capital(string text) => text.Length == 0 ? text : char.ToUpperInvariant(text[0]) + text[1..];

    private static void Blink(Label label, bool isMore)
    {
        label.AddThemeColorOverride("font_color", isMore ? Style.Good : Style.Terracotta);
        var tween = label.CreateTween();
        tween.TweenInterval(0.7);
        tween.TweenCallback(Callable.From(() => label.AddThemeColorOverride("font_color", Style.Ink)));
    }
}

/// <summary>A thin line that fills during a season.</summary>
internal sealed partial class SeasonBar : Control
{
    private float _share;

    public SeasonBar()
    {
        CustomMinimumSize = new(120, 5);
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public float Share
    {
        get => _share;
        set
        {
            if (Mathf.Abs(value - _share) > 0.002f)
            {
                _share = value;
                QueueRedraw();
            }
        }
    }

    public override void _Draw()
    {
        DrawStyleBox(Style.Box(new Color("cbb994"), Style.Bronze, 2, 1), new Rect2(Vector2.Zero, Size));
        DrawStyleBox(Style.Box(Style.Terracotta, Style.TerracottaDark, 2, 0), new Rect2(1, 1, Mathf.Max(3, (Size.X - 2) * _share), Size.Y - 2));
    }
}
