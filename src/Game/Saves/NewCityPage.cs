using System.Globalization;
using Godot;
using Terra.Game.Interface;
using Terra.Play.Maps;
using Terra.Sim.Civilizations;

namespace Terra.Game.Saves;

/// <summary>
/// The page of a new city: the people, and a row of cards with the lands. A click or an arrow chooses one. The button, Enter on the
/// card or a double click starts there.
/// </summary>
internal abstract partial class MenuLayer
{
    private const float DetailHeight = 78;
    private const int CardsInView = 6;

    protected void ShowNew()
    {
        // Null is the new land of the number.
        string? chosen = null;
        var people = Civilization.Rome;
        var number = NumberField();
        void Begin()
        {
            var (place, map) = (chosen, MapOf(number.Text));
            Leave(() => place is null ? Session.New(map, people) : Session.New(place, people));
        }
        number.TextSubmitted += _ => Begin();

        var land = new LandCard("new", Texts, Begin);
        List<LandCard> cards = [land, .. RealPlaces.Names.Select(name => new LandCard(name, Texts, Begin, RealPlaces.PictureOf(name)))];
        var ofNumber = Style.Column(
            6,
            Style.Row(12, Middle(Style.Text(Texts["menu.map"], 17)), number, Choice("menu.other-map", () => number.Text = $"{Other()}", 16)),
            Centered(Style.Text(Texts["menu.new.help"], 14, Style.SoftInk)));
        ofNumber.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
        var ofPlace = Centered(Style.Paragraph(Texts["place.sources"], LandCard.Width * 4, 14, Style.SoftInk));
        ofPlace.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
        void Choose(LandCard card)
        {
            chosen = card == land ? null : card.Place;
            cards.ForEach(other => other.IsChosen = other == card);
            (ofNumber.Visible, ofPlace.Visible) = (chosen is null, chosen is not null);
        }
        foreach (var (at, card) in cards.Index())
        {
            card.Chosen += () => Choose(card);
            card.Strayed += land.Hold;
            card.Moved += step => cards[Math.Clamp(at + step, 0, cards.Count - 1)].Hold();
        }
        Choose(land);

        // The card asks for the number, because Godot sends no signal when the button writes it.
        land.ShowLand(() => MapOf(number.Text));

        // The same height for both, so the page never moves under the mouse.
        var detail = Style.Quiet(new MarginContainer { CustomMinimumSize = new(0, DetailHeight) });
        detail.AddChild(ofNumber);
        detail.AddChild(ofPlace);
        var row = new ScrollContainer
        {
            CustomMinimumSize = new(((LandCard.Width + LandCard.Gap) * Math.Min(cards.Count, CardsInView)) - LandCard.Gap, LandCard.Height + LandCard.Gap),
            VerticalScrollMode = ScrollContainer.ScrollMode.Disabled,
            FollowFocus = true,
        };
        row.AddChild(Style.Row((int)LandCard.Gap, [.. cards]));
        var (begin, back) = (Choice("menu.begin", Begin, 26, true), Choice("menu.back", () => Go(ShowFirst)));
        (begin.CustomMinimumSize, back.CustomMinimumSize) = (new(320, 0), new(160, 0));
        var last = Style.Row(12, back, begin);
        last.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
        Control[] parts = [row, detail, last];
        Page(Texts["menu.new"], Session.Offered.Count > 1 ? [Peoples(choice => people = choice), .. parts] : parts);
        cards.ForEach(card => card.Below = card == land ? number : begin);

        // Later than the page, which gives the keyboard to its first button.
        land.Hold();
    }

    // One button for each civilization. With only one there is nothing to choose, so the page leaves the row out.
    private static HBoxContainer Peoples(Action<Civilization> choose)
    {
        Dictionary<Civilization, StoneButton> buttons = [];
        void Choose(Civilization people)
        {
            choose(people);
            foreach (var (other, button) in buttons)
            {
                button.IsActive = other == people;
            }
        }
        foreach (var people in Session.Offered)
        {
            buttons[people] = new($"menu.civilization.{people}", Texts[$"civilization.{people}"], () => Choose(people), 18);
            buttons[people].CustomMinimumSize = new(LandCard.Width, 0);
        }
        Choose(Session.Offered[0]);
        var row = Style.Row(10, [.. buttons.Values]);
        row.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
        return row;
    }

    private static LineEdit NumberField()
    {
        var number = new LineEdit
        {
            Text = $"{(Session.Folder.Newest is null ? Session.FirstMap : Other())}",
            MaxLength = 9,
            Alignment = HorizontalAlignment.Center,
            CustomMinimumSize = new(150, 0),
        };
        number.AddThemeFontSizeOverride("font_size", 20);
        number.AddThemeColorOverride("font_color", Style.Ink);
        number.AddThemeColorOverride("caret_color", Style.Ink);
        number.AddThemeStyleboxOverride("normal", Style.Box(Style.Paper, Style.Bronze, 5, 2));
        number.AddThemeStyleboxOverride("focus", Style.Box(new Color(1, 1, 1, 0), Style.Terracotta, 5, 2));
        number.TextChanged += text =>
        {
            var digits = string.Concat(text.Where(char.IsAsciiDigit));
            if (digits != text)
            {
                number.Text = digits;
                number.CaretColumn = digits.Length;
            }
        };
        return number;
    }

    private static ulong MapOf(string text) => ulong.TryParse(text, CultureInfo.InvariantCulture, out var map) ? map : Session.FirstMap;

    private static Label Middle(Label label)
    {
        label.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        return label;
    }
}
