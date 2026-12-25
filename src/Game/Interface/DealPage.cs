using Godot;
using Terra.Game.Play;
using Terra.Play.Diplomacy;
using Terra.Play.Keys;
using Terra.Play.Words;
using Terra.Sim.Deals;
using Terra.Sim.Orders;

namespace Terra.Game.Interface;

/// <summary>
/// The page of the deals: what goes on and until when, and a new deal with the two lists "we give" and "we get". It takes
/// the place of the page of the neighbor.
/// </summary>
internal sealed partial class DealPage : MarblePlate
{
    private const float LeastTop = 62;
    private const float Side = 14;
    private const float ListWide = 370;
    private const float Gap = 26;
    private const float StopWide = 178;
    private const int TicksBetweenLooks = 40;

    private readonly PlayState _play;
    private readonly IconStudio _studio;
    private (DealParts, DealParts, bool, string?, int, string?) _seen;
    private long _seenAt = long.MinValue;
    private int _asked;
    private DealDraft? _sent;
    private string _shape = "";

    public DealPage(PlayState play, IconStudio studio)
        : base(14)
    {
        (_play, _studio) = (play, studio);
        Visible = false;

        // The lines of a new page get their height a moment later. The page takes its place then, and not with the next look:
        // else its buttons move away below a finger that comes down in between.
        MinimumSizeChanged += Place;
    }

    public DealPage()
        : this(null!, null!)
    {
    }

    private Texts Texts => _play.Texts;

    private Sim.Core.World World => _play.Whole;

    /// <summary>Builds the page again only when a word changed. The rules answer some times in a second, and after each click.</summary>
    public void Refresh()
    {
        if (_sent?.IsOnTheWay(World) == true)
        {
            _play.Say(Texts["deal.sent", RelationWords.Name(World, _sent.City)]);
            _sent = null;
        }
        IsOpen = _play.IsDealsOpen;
        if (!IsOpen)
        {
            (_seenAt, _asked) = (long.MinValue, 0);
            return;
        }
        var draft = _play.Draft;

        // Somebody can be free at any moment, and a deal can end. The player must not wait for these two.
        var now = (draft.Gives, draft.Gets, draft.IsEachSeason, DealWords.Obstacle(World, Texts, draft), DealWords.Rows(World, Texts, draft.City).Count, draft.Limit);
        // A new page takes the button away below a finger that is still down, and the click gets lost.
        if (!Input.IsMouseButtonPressed(MouseButton.Left) && (now != _seen || _seenAt == long.MinValue || Math.Abs(World.Now - _seenAt) > TicksBetweenLooks))
        {
            (_seen, _seenAt) = (now, World.Now);
            Look(draft, now.Item4);
        }
        Place();
    }

    private void Place()
    {
        ResetSize();
        var screen = GetViewportRect().Size;
        var top = Mathf.Max(LeastTop, TopBar.End + 6);
        Scale = Vector2.One * Mathf.Min(1, Mathf.Min((screen.X - (2 * Side)) / Size.X, (screen.Y - top - 6) / Size.Y));
        Position = new(Side, Mathf.Max(top, (screen.Y - (Size.Y * Scale.Y)) * 0.36f));
    }

    private void Look(DealDraft draft, string? obstacle)
    {
        var city = draft.City;
        var rows = DealWords.Rows(World, Texts, city);
        // A trade that a deal began goes on after it. Its button is on the page of the neighbor.
        var trades = RelationWords.Deals(World, Texts, city).Where(trade => !trade.IsView).Select(trade => $"{trade.Text}. {trade.State}").ToArray();
        var (ours, theirs) = (DealWords.Options(World, Texts, city, true, draft), DealWords.Options(World, Texts, city, false, draft));
        var (reply, hint) = (DealWords.Reply(World, Texts, city), DealWords.Hint(World, Texts, draft));
        var threat = DealWords.Threat(World, city);
        var shape = string.Join('|', rows.Select(row => $"{row.Id},{string.Join(',', row.Gives)},{string.Join(',', row.Gets)},{row.Cost}")
            .Concat(trades).Concat(ours.Concat(theirs).Select(option => $"{option.Id},{option.Name}"))
            .Append($"{draft.Gives};{draft.Gets};{draft.IsEachSeason};{reply};{hint};{obstacle};{threat?.LastDay};{_asked}"));
        if (shape == _shape)
        {
            return;
        }
        _shape = shape;
        Style.Clear(this);
        var page = Style.Column(9, Head(city));
        if (threat is not null)
        {
            var give = Words("deal.give-in", Sign.Danger, () => draft.Take(threat.GivenBy(Sim.Cities.Ownership.FirstCity), threat.GivenBy(city)), "GiveIn");
            page.AddChild(Style.Row(10, Style.Paragraph(DealWords.Warning(World, Texts, city, threat), (2 * ListWide) - 190, Style.Body, Style.Bad), give));
        }
        page.AddChild(Title("deal.running"));
        foreach (var (row, number) in rows.Select((row, number) => (row, number)))
        {
            page.AddChild(Running(row, number));
        }
        foreach (var trade in trades)
        {
            page.AddChild(Style.Paragraph(trade, (2 * ListWide) + Gap, Style.Small, Style.SoftInk));
        }
        if (rows.Count + trades.Length == 0)
        {
            page.AddChild(Style.Text(Texts["deal.running.none"], Style.Small, Style.SoftInk));
        }
        page.AddChild(new PartLine());
        page.AddChild(Style.Row(12, Title("deal.new"), Rhythm(draft)));
        if (reply is not null)
        {
            page.AddChild(Answer(draft, city, reply));
        }
        page.AddChild(Style.Row((int)Gap, List(draft, ours, true), List(draft, theirs, false)));
        page.AddChild(new PartLine());
        page.AddChild(End(draft, city, hint, obstacle));
        AddChild(page);
    }

    private HBoxContainer Head(int city)
    {
        var title = Style.Text(Texts["deal.title", RelationWords.Name(World, city)], Style.Head, Style.TerracottaDark, true);
        title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        var close = new SlotButton(28, "", _play.ToggleRelation, sign: Sign.Close) { IsBare = true, Tip = () => new(Texts["command.close"], Key: Texts.KeyOf(KeyActions.Neighbors)) };
        return Style.Row(12, new Glyph(Sign.Pennant, 34), title, Words("deal.back", Sign.Pennant, _play.CloseDeals, "DealBack"), close);
    }

    // What we give is always on the left, as in the new deal below.
    private VBoxContainer Running(DealLine row, int number)
    {
        VBoxContainer Of(string title, IReadOnlyList<string> parts, float width)
        {
            var list = Style.Column(0, Style.Text(Texts[title], Style.Small, Style.SoftInk));
            list.CustomMinimumSize = new(width, 0);
            foreach (var part in parts.DefaultIfEmpty(Texts["deal.part.nothing"]))
            {
                list.AddChild(Style.Paragraph(part, width, Style.Body));
            }
            return list;
        }
        var isSure = _asked == row.Id;
        var key = (row.IsBreach ? "deal.stop" : "deal.let-go") + (isSure ? "-sure" : "");
        var stop = Words(key, isSure ? Sign.Danger : Sign.Close, () => Stop(row.Id), $"StopDeal{number}", row.IsBreach ? $"{Texts[$"{key}.help"]} {row.Cost}" : null);

        // The question has more words, and the page must not grow with it.
        stop.CustomMinimumSize = new(StopWide, 0);
        var line = Style.Row(14, Of("deal.we-give", row.Gives, 279), Of("deal.we-get", row.Gets, 279), stop);

        // The cost is always there: a line that comes with the question would move the button away from the finger.
        return Style.Column(2, line, Style.Paragraph(row.Cost, (2 * ListWide) + Gap, Style.Small, isSure ? Style.Bad : Style.SoftInk));
    }

    // A broken word costs much and nobody can take it back, so it needs a second click.
    private void Stop(int deal)
    {
        if (_asked == deal)
        {
            _play.Give([new EndDeal(deal)]);
        }
        (_asked, _seenAt) = (_asked == deal ? 0 : deal, long.MinValue);
    }

    private WordButton Rhythm(DealDraft draft)
    {
        var key = draft.IsEachSeason ? "deal.season" : "deal.once";
        return Words(key, Sign.ChangeEffort, draft.ChangeRhythm, "DealRhythm");
    }

    private HBoxContainer Answer(DealDraft draft, int city, string words)
    {
        var line = Style.Row(10, new Glyph(Sign.Person, 22), Style.Paragraph(words, (2 * ListWide) - 190, Style.Body, Style.Care));
        if (DealTalks.LastReply(World, city, Sim.Cities.Ownership.FirstCity) is { IsCounter: true } reply)
        {
            line.AddChild(Words("deal.take-price", Sign.Done, () => draft.Take(reply.Gives, reply.Gets), "TakePrice"));
        }
        return line;
    }

    private VBoxContainer List(DealDraft draft, IReadOnlyList<DealOption> options, bool isGift)
    {
        var list = Style.Column(5, Title(isGift ? "deal.we-give" : "deal.we-get"));
        list.CustomMinimumSize = new(ListWide, 0);
        var goods = new HFlowContainer { CustomMinimumSize = new(ListWide, 0) };
        goods.AddThemeConstantOverride("h_separation", 7);
        foreach (var option in options.Where(option => option.IsGoods))
        {
            goods.AddChild(Goods(draft, option, isGift));
        }
        if (goods.GetChildCount() > 0)
        {
            list.AddChild(goods);
        }
        else
        {
            goods.QueueFree();
        }
        foreach (var option in options.Where(option => !option.IsGoods))
        {
            list.AddChild(Promise(draft, option, isGift));
        }
        return list;
    }

    // One click on the picture is one load more, and the small sign below it takes one away.
    private VBoxContainer Goods(DealDraft draft, DealOption option, bool isGift)
    {
        var amount = draft.Chosen(isGift, option.Part) is { } part ? part.Load.Amount * part.Loads : 0;
        var more = TipLayer.For(
            new WordButton(
                Style.Row(5, TopBar.Picture(_studio.Of(option.Part.Load.Good), 28), Style.Text(amount == 0 ? "+" : $"{amount}", Style.Body, amount == 0 ? Style.SoftInk : Style.Good)),
                () => draft.Change(isGift, option.Part, 1))
            { Name = option.Id },
            () => new(option.Name, option.Text));
        var less = new WordButton(Style.Text("−", Style.Body), () => draft.Change(isGift, option.Part, -1)) { Name = $"Less{option.Id}", IsPlain = amount == 0 };
        less.Modulate = amount == 0 ? Colors.Transparent : Colors.White;
        return Style.Column(3, more, less);
    }

    private static WordButton Promise(DealDraft draft, DealOption option, bool isGift)
    {
        var isIn = draft.Chosen(isGift, option.Part) is not null;
        var button = new WordButton(
            Style.Row(7, new Glyph(isIn ? Sign.Done : Sign.None, 16, Style.Good), Style.Paragraph(option.Name, ListWide - 60, Style.Body, isIn ? Style.Good : Style.Ink)),
            () =>
            {
                if (option.Trade is { } trade)
                {
                    draft.Toggle(trade);
                }
                else
                {
                    draft.Toggle(isGift, option.Part);
                }
            })
        { Name = option.Id };
        return TipLayer.For(button, () => new(option.Name, option.Text));
    }

    private VBoxContainer End(DealDraft draft, int city, string hint, string? obstacle)
    {
        var send = new WordButton(Style.Row(6, new Glyph(Sign.Person, 17), Style.Text(Texts["deal.send"], Style.Body)), () => Send(draft), obstacle is not null) { Name = "SendDeal" };
        TipLayer.For(send, () => new(Texts["deal.send"], obstacle ?? Texts["deal.send.help"]));
        var isLikely = DealWords.IsLikely(World, draft);
        var shown = draft.Limit is null ? obstacle ?? hint : hint;
        var words = Style.Paragraph(shown, (2 * ListWide) - 190, Style.Body, draft.IsEmpty || (obstacle is null && isLikely is null) ? Style.SoftInk : obstacle is null && isLikely == true ? Style.Good : Style.Care);
        var end = Style.Column(4, Style.Paragraph($"{Texts["deal.we-give"]}: {DealWords.List(World, Texts, draft.Gives, Sim.Cities.Ownership.FirstCity)}. {Texts["deal.we-get"]}: {DealWords.List(World, Texts, draft.Gets, city)}.", (2 * ListWide) + Gap, Style.Body));

        // Without a cost its line stays empty, so the page does not move with the first choice.
        end.AddChild(Style.Paragraph(DealWords.Cost(World, Texts, draft) ?? " ", (2 * ListWide) + Gap, Style.Small, Style.SoftInk));
        end.AddChild(Style.Row(12, words, send));
        return end;
    }

    // The rules answer a moment later. The draft stays until a messenger has it.
    private void Send(DealDraft draft)
    {
        _play.Give([draft.Order]);
        _sent = draft;
    }

    private Label Title(string key) => Style.Text(Texts[key], Style.Name, Style.Ink, true);

    private WordButton Words(string key, Sign sign, Action press, string name, string? help = null)
    {
        var button = new WordButton(Style.Row(6, new Glyph(sign, 17), Style.Text(Texts[key], Style.Body)), press) { Name = name, SizeFlagsVertical = SizeFlags.ShrinkCenter };
        return TipLayer.For(button, () => new(Texts[key], help ?? Texts[$"{key}.help"]));
    }
}
