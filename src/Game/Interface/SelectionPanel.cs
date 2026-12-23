using Godot;
using Terra.Game.Goods;
using Terra.Game.People;
using Terra.Game.Play;
using Terra.Play.Selections;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Terrain;
using Terra.Sim.Work;
using Tree = Terra.Sim.Terrain.Tree;

namespace Terra.Game.Interface;

/// <summary>The panel at the bottom left. It says who or what is selected, in words.</summary>
internal sealed partial class SelectionPanel : MarblePlate
{
    private const float Wide = 292;
    private const float PersonWide = 236;
    private const float MoodWide = 232;
    private const int MostReasons = 5;
    private const int MostRelatives = 6;
    private const int MostFaces = 21;

    private readonly PlayState _play;
    private readonly IconStudio _studio;
    private readonly List<Action> _live = [];
    private (int, string) _shape;

    public SelectionPanel(PlayState play, IconStudio studio)
        : base(true, 11, 4)
    {
        (_play, _studio) = (play, studio);
        CustomMinimumSize = new(0, 0);
        Visible = false;
    }

    public SelectionPanel()
        : this(null!, null!)
    {
    }

    private Texts Texts => _play.Texts;

    private Sim.Core.World World => _play.World;

    /// <summary>Builds the panel again only for another selection. Else it only changes the words.</summary>
    public void Refresh()
    {
        var items = _play.Selection.Items;
        Visible = items.Count > 0;
        if (!Visible)
        {
            _shape = default;
            return;
        }
        var shape = (_play.Selection.Version, items.Count == 1 ? $"{Kind.Of(World, items[0])}" : "");
        if (shape != _shape)
        {
            _shape = shape;
            _live.Clear();
            Style.Clear(this);
            AddChild(items.Count == 1 ? One(items[0]) : Many(items));
        }
        foreach (var update in _live)
        {
            update();
        }
        ResetSize();
        Position = new(14, GetViewportRect().Size.Y - Size.Y - 14);
    }

    private HBoxContainer One(int id) => Kind.Of(World, id) switch
    {
        { IsPerson: true } => Person(id),
        { IsBuilt: true } kind => Building(id, kind),
        { Thing: Thing.Pile } => Card(
            _studio.Of(World.Get<Pile>(new(id)).Good),
            () => World.TryGet<Pile>(new(id), out var pile) ? TopBar.Capital(Texts[$"units.{pile.Good}", pile.Amount]) : "",
            () => Texts["pile"]),
        { Thing: Thing.Tree } => Card(_studio.Of(Good.Wood), () => Texts["tree"], () => World.TryGet<Tree>(new(id), out var tree) ? Texts["tree.gives", Texts["units.Wood", Timber.Logs(tree)]] : ""),
        _ => Card(_studio.Of(Good.Stone), () => Texts["stone"], () => Texts["stone.gives"]),
    };

    private HBoxContainer Card(Texture2D picture, Func<string> title, Func<string> text, params Control[] more) =>
        Card(picture, title, text, Wide, more);

    private HBoxContainer Card(Texture2D picture, Func<string> title, Func<string> text, float width, params Control[] more)
    {
        var words = Style.Column(3, Live(Style.Text("", 19, Style.TerracottaDark, true), title), Live(Style.Paragraph("", width, 15), text));
        foreach (var part in more)
        {
            words.AddChild(part);
        }
        return Style.Row(12, Framed(picture, 92), words);
    }

    private HBoxContainer Person(int id)
    {
        var entity = new Entity(id);
        var citizen = World.Get<Citizen>(entity);
        var hands = Style.Row(6);
        var before = "";
        _live.Add(() =>
        {
            var held = World.TryGet<Hands>(entity, out var now) ? now : Hands.Empty;
            var text = Texts["hands", PersonWords.Hands(World, Texts, id)];
            if (text == before)
            {
                return;
            }
            before = text;
            Style.Clear(hands);
            if (held.Load != Good.None)
            {
                hands.AddChild(TopBar.Picture(_studio.Of(held.Load), 24));
            }
            else if (held.HasTool)
            {
                hands.AddChild(TopBar.Picture(_studio.Of(Good.Tool), 24));
            }
            hands.AddChild(Style.Text(text, 14, Style.SoftInk));
        });
        var skill = new SkillLine();
        _live.Add(() =>
        {
            var best = PersonWords.BestSkill(World, id);
            skill.Set(best is { } known ? Texts[$"skill.{known.Skill}"] : Texts["skill.none"], best?.Level / 1000f);
        });
        TipLayer.For(skill, () => new(Texts["body"], Texts["body.values", citizen.Strength, citizen.Speed, citizen.Fitness, Body.MostWeight(citizen, World.Now)], Texts["skill.help"]));
        var card = Card(
            Portrait(id),
            () => $"{PersonWords.Name(World, id)}",
            () => PersonWords.Doing(World, Texts, id),
            PersonWide,
            Live(Style.Paragraph("", PersonWide, 14, Style.SoftInk), () => $"{PersonWords.Job(World, Texts, id)} · {Texts["years", Body.Age(citizen, World.Now)]}"),
            hands,
            skill);

        // The people of a test have no needs, so they have no mood and no home.
        return NeedWords.Bars(World, id).Count == 0 ? card
            : Style.Row(12, Style.Column(8, card, Relatives(id)), Style.Quiet(new VSeparator()), Style.Column(7, Bars(id), Health(id), Mood(id)));
    }

    private GridContainer Bars(int id)
    {
        var grid = Style.Quiet(new GridContainer { Columns = 2 });
        grid.AddThemeConstantOverride("h_separation", 14);
        grid.AddThemeConstantOverride("v_separation", 6);
        foreach (var (first, sign) in NeedWords.Bars(World, id).Zip((Sign[])[Sign.Food, Sign.Water, Sign.Sleep, Sign.Warmth]))
        {
            var bar = new NeedLine(sign);
            NeedBar Now() => NeedWords.Bars(World, id).FirstOrDefault(need => need.Name == first.Name) ?? first;
            _live.Add(() => bar.Set(Now().Share, Now().Level));
            grid.AddChild(TipLayer.For(bar, () => new($"{Texts[first.Title]}: {Now().Share * 100:F0} %", Texts[Now().Help])));
        }
        return grid;
    }

    private Label Health(int id)
    {
        var label = Live(Style.Text("", 14, Style.Bad), () => NeedWords.Health(World, Texts, id));
        _live.Add(() => label.Visible = label.Text.Length > 0);
        return label;
    }

    // The face, the wish to go away, and then the reasons with the strongest first.
    private VBoxContainer Mood(int id)
    {
        var list = Style.Column(2);
        list.CustomMinimumSize = new(MoodWide, 0);
        var before = "";
        _live.Add(() =>
        {
            var mood = Terra.Sim.Moods.Mood.Of(World, new(id));
            var isLeaving = MoodWords.ThinksOfLeaving(World, id);
            var now = $"{mood.Value}|{mood.Reasons}|{isLeaving}";
            if (now == before)
            {
                return;
            }
            before = now;
            Style.Clear(list);
            var level = MoodWords.LevelOf(mood.Value);
            var head = Style.Row(7, new Glyph(Style.FaceOf(level), 24, Style.Of(level)), Style.Text(Texts["mood.title", MoodWords.Name(Texts, mood.Value)], 16, Style.Ink, true));
            list.AddChild(TipLayer.For(head, () => new(Texts["mood"], Texts["mood.help"])));
            if (isLeaving)
            {
                var warning = Style.Row(7, new Glyph(Sign.Warning, 17, Style.Bad), Style.Text(Texts["mood.leaving"], 14, Style.Bad));
                list.AddChild(TipLayer.For(warning, () => new(Texts["mood.leaving"], Texts["mood.leaving.help"])));
            }
            var reasons = MoodWords.Reasons(World, id);
            foreach (var reason in reasons.Take(MostReasons))
            {
                var isGood = reason.Value > 0;
                list.AddChild(Style.Row(7, new Glyph(isGood ? Sign.Up : Sign.Down, 13, isGood ? Style.Good : Style.Bad), Style.Text(Texts[reason.Key], 14)));
            }
            if (reasons.Count == 0)
            {
                list.AddChild(Style.Text(Texts["mood.none"], 14, Style.SoftInk));
            }
            else if (reasons.Count > MostReasons)
            {
                var rest = string.Join('\n', reasons.Skip(MostReasons).Select(reason => $"{(reason.Value > 0 ? "+" : "-")} {Texts[reason.Key]}"));
                list.AddChild(TipLayer.For(Style.Text(Texts["notice.more", reasons.Count - MostReasons], 13, Style.SoftInk), () => new(Texts["mood"], rest)));
            }
        });
        return list;
    }

    // The home first, and then a face for each relative. A click selects it.
    private HBoxContainer Relatives(int id)
    {
        var row = Style.Row(5);
        var before = "";
        _live.Add(() =>
        {
            var home = FamilyWords.HomeOf(World, id);
            var family = FamilyWords.Of(World, id);
            var now = $"{home}|{string.Join(',', family.Select(relative => relative.Id))}";
            if (now == before)
            {
                return;
            }
            before = now;
            Style.Clear(row);
            if (home != 0 && World.TryGet<Building>(new(home), out var building))
            {
                row.AddChild(new SlotButton(42, "", () => _play.Selection.Click(home, false), _studio.Of(building.Type))
                {
                    Name = "Home",
                    Tip = () => new(Texts["home"], Texts[$"building.{building.Type}"]),
                });
            }
            else
            {
                row.AddChild(Style.Row(5, new Glyph(Sign.Bed, 20, Style.Bad), Style.Text(Texts["home.none"], 14, Style.Bad)));
            }
            foreach (var (relative, number) in family.Take(MostRelatives).Select((relative, number) => (relative, number)))
            {
                var face = Face(relative.Id, 42, Texts[$"kin.{relative.Kin}"]);
                face.Name = $"Relative{number}";
                row.AddChild(face);
            }
            if (family.Count > MostRelatives)
            {
                row.AddChild(Style.Text($"+{family.Count - MostRelatives}", 14, Style.SoftInk));
            }
            else if (family.Count == 0)
            {
                row.AddChild(Style.Text(Texts["kin.none"], 13, Style.SoftInk));
            }
        });
        return row;
    }

    // Who lives here, the food and the wood.
    private VBoxContainer Home(Entity home)
    {
        var beds = Style.Text("", 13, Style.SoftInk);
        var faces = Style.Row(4);
        var before = "";
        _live.Add(() =>
        {
            var people = World.Has<Building>(home) ? HomeWords.People(World, home.Id) : [];
            var count = World.Has<Building>(home) ? HomeWords.Beds(World, home.Id) : 0;
            var now = string.Join(',', people);
            if (now == before && faces.GetChildCount() > 0)
            {
                return;
            }
            before = now;
            beds.Text = Texts["home.beds", people.Count, count];
            Style.Clear(faces);
            for (var i = 0; i < Math.Max(people.Count, count); i++)
            {
                Control place = i < people.Count ? Face(people[i], 38)
                    : TipLayer.For(new EmptyPlace(), () => new(Texts["home.free-bed"], Texts["home.free-bed.help"]));
                place.Name = $"Resident{i}";
                faces.AddChild(place);
            }
        });
        var food = Style.Row(4);
        food.AddChild(Supply(home, Good.Bread));
        food.AddChild(Supply(home, Good.Grain));
        food.AddChild(Live(Style.Text("", 14, Style.SoftInk), () => World.Has<Building>(home) ? HomeWords.Food(World, Texts, home.Id) : ""));
        var words = Style.Text("", 14);
        _live.Add(() =>
        {
            if (World.Has<Building>(home))
            {
                (words.Text, var level) = HomeWords.Firewood(World, Texts, home.Id);
                words.AddThemeColorOverride("font_color", level == Level.Good ? Style.SoftInk : Style.Of(level));
            }
        });
        return Style.Column(
            5, beds, faces,
            TipLayer.For(food, () => new(Texts["home.pantry"], Texts["home.pantry.help"])),
            TipLayer.For(Style.Row(4, Supply(home, Good.Wood), words), () => new(Texts["fire"], Texts["fire.help"])));
    }

    private HBoxContainer Supply(Entity home, Good good)
    {
        var amount = Live(Style.Text("", 14), () => $"{(World.TryGet<Stock>(home, out var stock) ? stock.Held[good] : 0)}");
        amount.CustomMinimumSize = new(20, 0);
        return Style.Row(2, TopBar.Picture(_studio.Of(good), 24), amount);
    }

    private HBoxContainer Building(int id, Kind kind)
    {
        var entity = new Entity(id);
        List<Control> parts = [];
        if (kind.Thing != Thing.Building)
        {
            var bar = new SkillLine();
            var isSite = kind.Thing == Thing.Site;
            _live.Add(() => bar.Set(Texts["progress"], (isSite ? Construction.Progress(World, entity) : Demolishing.Progress(World, entity)) / 1000f));
            parts.Add(bar);
        }
        else
        {
            if (BuildingWords.Recipe(Texts, kind.Type) is { } recipe)
            {
                parts.Add(Style.Text(recipe, 14, Style.SoftInk));
            }
            if (BuildingKinds.Of(kind.Type).Jobs is var jobs and > 0)
            {
                parts.Add(Workers(entity, jobs));
            }
        }
        if (kind.Thing == Thing.Building && HomeWords.IsHome(World, id))
        {
            parts.Add(Home(entity));
        }
        else if (kind.Type != BuildingType.Road)
        {
            parts.Add(Stock(entity));
        }
        return Card(
            _studio.Of(kind.Type),
            () => Texts[$"building.{kind.Type}"],
            () => World.Has<Building>(entity) ? BuildingWords.State(World, Texts, id) : "",
            [.. parts]);
    }

    // One face for each worker, and an empty place for each open job.
    private HBoxContainer Workers(Entity building, int jobs)
    {
        var row = Style.Row(4);
        var before = "";
        _live.Add(() =>
        {
            var workers = HireSystem.Workers(World, building);
            var now = string.Join(',', workers.Select(worker => worker.Id));
            if (now == before && row.GetChildCount() > 0)
            {
                return;
            }
            before = now;
            Style.Clear(row);
            foreach (var worker in workers)
            {
                row.AddChild(Face(worker.Id, 38));
            }
            for (var i = workers.Count; i < jobs; i++)
            {
                row.AddChild(new EmptyPlace());
            }
            row.AddChild(Style.Text(Texts["workers", workers.Count, jobs], 13, Style.SoftInk));
        });
        return row;
    }

    private HBoxContainer Stock(Entity building)
    {
        var row = Style.Row(9);
        var before = "";
        _live.Add(() =>
        {
            var isSite = World.Has<Site>(building);
            var held = World.TryGet<Stock>(building, out var stock) ? stock.Held : Amounts.Empty;
            var now = $"{held}|{isSite}";
            if (now == before)
            {
                return;
            }
            before = now;
            Style.Clear(row);
            foreach (var good in GoodKinds.All)
            {
                var limit = World.Has<Building>(building) ? Storage.Limit(World, building, good) : 0;
                if (held[good] == 0 && (limit == 0 || !isSite))
                {
                    continue;
                }
                row.AddChild(Style.Row(2, TopBar.Picture(_studio.Of(good), 24), Style.Text(isSite ? $"{held[good]}/{limit}" : $"{held[good]}", 14)));
            }
        });
        return row;
    }

    private VBoxContainer Many(IReadOnlyList<int> items)
    {
        var types = _play.Selection.Types(World);
        var row = Style.Row(6);
        foreach (var kind in types)
        {
            var count = items.Count(id => Kind.Of(World, id) == kind);
            var isActive = _play.Selection.Focus is not { } focus || focus == kind;
            row.AddChild(Style.Text(NameOf(kind, count), 16, isActive ? Style.TerracottaDark : new Color(Style.SoftInk, 0.55f), true));
        }
        var faces = Style.Quiet(new GridContainer { Columns = 7 });
        faces.AddThemeConstantOverride("h_separation", 4);
        faces.AddThemeConstantOverride("v_separation", 4);
        foreach (var id in items.Take(MostFaces))
        {
            faces.AddChild(Face(id, 46));
        }
        if (items.Count > MostFaces)
        {
            row.AddChild(Style.Text($"+{items.Count - MostFaces}", 14, Style.SoftInk));
        }
        return Style.Column(6, row, faces, Style.Text(Texts["many.help"], 12, Style.SoftInk));
    }

    private string NameOf(Kind kind, int count) => kind.Thing switch
    {
        Thing.Adult or Thing.Child or Thing.Site or Thing.Demolition => Texts[$"many.{kind.Thing}", count],
        Thing.Building => $"{Texts[$"building.{kind.Type}"]} ×{count}",
        _ => Texts["many.things", count],
    };

    // A small picture that selects its thing.
    private SlotButton Face(int id, float size, string kin = "")
    {
        var kind = Kind.Of(World, id);
        var picture = kind.IsPerson
            ? Portrait(id)
            : kind.IsBuilt ? _studio.Of(kind.Type) : _studio.Of(Good.Wood);
        return new SlotButton(size, "", () => _play.Selection.Click(id, Input.IsKeyPressed(Key.Shift)), picture)
        {
            Tip = () => Kind.Of(World, id).IsPerson
                ? new(PersonWords.Name(World, id), kin.Length > 0 ? kin : PersonWords.Doing(World, Texts, id), PersonWords.Job(World, Texts, id))
                : new(Texts[$"building.{kind.Type}"], World.Has<Building>(new(id)) ? BuildingWords.State(World, Texts, id) : ""),
        };
    }

    private Texture2D Portrait(int id)
    {
        var citizen = World.Get<Citizen>(new(id));
        return _studio.Of(id, RomanLooks.Of(id, citizen.Sex == Sex.Male, Body.Age(citizen, World.Now)));
    }

    private Label Live(Label label, Func<string> text)
    {
        _live.Add(() =>
        {
            var now = text();
            if (label.Text != now)
            {
                label.Text = now;
            }
        });
        return label;
    }

    private static PanelContainer Framed(Texture2D picture, float size)
    {
        var frame = Style.Quiet(new PanelContainer());
        var box = Style.Box(new Color("d9c7a3"), Style.Bronze, 6, 2);
        box.SetContentMarginAll(4);
        frame.AddThemeStyleboxOverride("panel", box);
        frame.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        frame.AddChild(TopBar.Picture(picture, size));
        return frame;
    }
}

/// <summary>A name with a thin bar below it, for a skill or the progress of a work.</summary>
internal sealed partial class SkillLine : VBoxContainer
{
    private readonly Label _name = Style.Text("", 13, Style.SoftInk);
    private readonly SeasonBar _bar = new();

    public SkillLine()
    {
        AddThemeConstantOverride("separation", 2);
        Style.Quiet(this);
        AddChild(_name);
        AddChild(_bar);
    }

    public void Set(string name, float? share)
    {
        _name.Text = share is { } part ? $"{name}  {part * 100:F0} %" : name;
        _bar.Visible = share is not null;
        _bar.Share = share ?? 0;
    }
}

/// <summary>An open job.</summary>
internal sealed partial class EmptyPlace : Control
{
    public EmptyPlace()
    {
        CustomMinimumSize = new(38, 38);
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public override void _Draw()
    {
        DrawStyleBox(Style.Box(new Color(Style.MarbleShade, 0.6f), new Color(Style.Bronze, 0.5f), 5, 1), new Rect2(Vector2.One, Size - (Vector2.One * 2)));
        DrawCircle(new(19, 15), 4.5f, new Color(Style.SoftInk, 0.25f), true, -1, true);
        DrawArc(new(19, 32), 8.5f, Mathf.Pi, Mathf.Tau, 16, new Color(Style.SoftInk, 0.25f), 3, true);
    }
}

/// <summary>The sign of a need with its bar. The color says if it is good, low or bad.</summary>
internal sealed partial class NeedLine : Control
{
    private const float Wide = 108;
    private const float High = 18;
    private readonly Glyph _sign;
    private float _share;
    private Color _color = Style.Good;

    public NeedLine()
        : this(Sign.Food)
    {
    }

    public NeedLine(Sign sign)
    {
        CustomMinimumSize = new(Wide, High);
        _sign = new Glyph(sign, High) { Size = new(High, High) };
        AddChild(_sign);
    }

    public void Set(float share, Level level)
    {
        var color = Style.Of(level);
        if (Mathf.Abs(share - _share) < 0.004f && color == _color)
        {
            return;
        }
        (_share, _color) = (share, color);
        _sign.Color = level == Level.Good ? Style.SoftInk : color;
        QueueRedraw();
    }

    public override void _Draw()
    {
        var bar = new Rect2(High + 6, 5, Size.X - High - 6, 9);
        DrawStyleBox(Style.Box(new Color("d8c9aa"), Style.Bronze, 4, 1), bar);
        var full = bar.Grow(-1);
        DrawStyleBox(Style.Box(_color, _color, 3, 0), new Rect2(full.Position, Mathf.Max(5, full.Size.X * _share), full.Size.Y));
    }
}
