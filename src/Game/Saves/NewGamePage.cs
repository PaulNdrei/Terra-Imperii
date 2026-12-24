using System.Globalization;
using Godot;
using Terra.Game.Interface;
using Terra.Play.Civilizations;
using Terra.Play.Maps;
using Terra.Play.Setup;
using Terra.Sim.Civilizations;
using Terra.Sim.Terrain;

namespace Terra.Game.Saves;

/// <summary>
/// The page that sets up a game: the lands, a large map with the start of each city, and a row for each city. The rows come
/// from <see cref="GameSetup"/>. Each choice has a value already, so the button "Start" is enough.
/// </summary>
internal abstract partial class MenuLayer
{
    // The page is wide, and it leaves the city visible around it. The map takes the room that the other parts leave.
    private const float WidestPage = 1330;
    private const float HighestPage = 700;
    private const float AroundPage = 12;
    private const float SmallestMap = 320;
    private const float LargestMap = 600;
    private const float SmallestSide = 340;
    private const float TitleHeight = 58;
    private const float RoomForHelp = 540;
    private const int LandGap = 4;
    private const float AboutLine = 24;

    protected void ShowNew()
    {
        ShowTitle(false);
        var room = _all.Size - (Vector2.One * 2 * (AroundPage + PageMargin));
        var (wide, high) = (Mathf.Min(room.X, WidestPage), Mathf.Min(room.Y, HighestPage) - TitleHeight);
        var side = Mathf.Clamp(Mathf.Min(high, wide - LandCard.Width - SmallestSide - (2 * Style.Wide)), SmallestMap, LargestMap);

        // The map and the button below the words end at one line.
        high = side > RoomForHelp ? side : Mathf.Max(high, side);
        var words = Mathf.Max(SmallestSide, wide - LandCard.Width - side - (2 * Style.Wide));
        var setup = Session.Setup();
        var luck = (ulong)Random.Shared.Next();
        var number = NumberField();
        GameChoices Choices() => setup.Choose(MapOf(number.Text), luck);
        void Start()
        {
            Session.Remember(setup);
            Begin(Choices());
        }
        number.TextSubmitted += _ => Start();

        // The finished pictures of the real places are small, and the large map takes them until its own is ready.
        var pictures = RealPlaces.Names.ToDictionary(name => name, PictureOf);
        var map = new LandMap(side, Texts, Choices, name => pictures.GetValueOrDefault(name)) { Later = () => GameChoices.Land(MapOf(number.Text)) };
        List<LandCard> cards = [.. setup.Choices.Single(choice => choice.Part == SetupPart.Map).Options.Select(place => new LandCard(place, Texts, Start) { Picture = pictures.GetValueOrDefault(place) })];
        map.Finished += (land, picture) =>
        {
            if (land.Place.Length == 0)
            {
                cards[0].Picture = picture;
            }
        };

        var name = Style.Text("", high > RoomForHelp ? Style.Page : Style.Head, Style.Ink, true);
        var about = Style.Paragraph("", words, Style.Lead);
        about.CustomMinimumSize = new(words, 2 * AboutLine);
        var facts = new LandFacts(Texts, words);
        var other = Choice("menu.other-map", () => number.Text = $"{Other(MapOf(number.Text))}", Style.Name);
        var ofNumber = Style.Row(12, Middle(Style.Text(Texts["menu.map"], Style.Lead)), number, other);
        var help = Style.Paragraph("", words, Style.Small, Style.SoftInk);
        List<SetupRow> rows = [.. setup.Choices.Where(choice => choice.Part != SetupPart.Map).Select(choice => new SetupRow(setup, choice, Texts, words, high > RoomForHelp))];
        SetupRow[] Rows(SetupPart part) => [.. rows.Where(row => setup.Choices.Single(choice => choice.Key == row.Key).Part == part)];

        var behind = Style.Column(8, [.. Rows(SetupPart.More), help]);
        behind.Visible = false;
        StoneButton more = null!;
        more = new("setup.more", Texts["setup.more"], () => (behind.Visible, more.Text) = (!behind.Visible, Texts[behind.Visible ? "setup.more" : "setup.less"]), Style.Name, ButtonKind.Quiet) { IsFlush = true };
        more.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;

        var begin = new StoneButton("menu.begin", Texts[NewWords.Begin], Start, Style.Head, true);
        var back = new StoneButton("menu.back", Texts["menu.back"], () => Go(ShowFirst), Style.Part, ButtonKind.Quiet) { SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin, IsFlush = true };

        void Show()
        {
            var isNew = setup[GameSetup.Place] == GameSetup.NewLand;
            cards.ForEach(card => card.IsChosen = card.Place == setup[GameSetup.Place]);
            (name.Text, about.Text) = (Texts[$"place.{setup[GameSetup.Place]}"], Texts[$"place.{setup[GameSetup.Place]}.help"]);
            help.Text = Texts[isNew ? "menu.new.help" : "place.sources"];
            ofNumber.Visible = isNew;
            facts.Show(map.Facts);
            map.Mine = ColorOf(setup[GameSetup.People]);
            map.Refresh();
            foreach (var row in rows)
            {
                var isAlone = row.Key == GameSetup.Neighbor && !map.HasRoom && Choices().Neighbor is not null;
                var flag = row.Key != GameSetup.Neighbor ? map.Mine : new Color(Style.Neighbor, isAlone || Choices().Neighbor is null ? 0.3f : 1);
                row.Refresh(flag, isAlone ? Texts["setup.neighbor.no-room"] : null);
            }
        }
        map.Finished += (_, _) => Show();
        rows.ForEach(row => row.Changed += Show);
        foreach (var (at, card) in cards.Index())
        {
            card.Chosen += () =>
            {
                setup[GameSetup.Place] = card.Place;
                Show();
            };
            card.Strayed += () => cards.Single(each => each.IsChosen).Hold();
            card.Moved += step =>
            {
                var isThere = at + step >= 0 && at + step < cards.Count;
                if (isThere)
                {
                    cards[at + step].Hold();
                }
                return isThere;
            };
        }

        var lands = new ScrollPart(Style.Column(LandGap, [.. cards]));
        var choices = new ScrollPart(Style.Column(2, [.. Rows(SetupPart.City), new PartLine(), more, behind]));
        var parts = Style.Row(
            Style.Wide,
            Style.Column(Style.Near, lands, back),
            map,
            Style.Column(Style.Near, name, about, facts, ofNumber, choices, begin));
        parts.CustomMinimumSize = new(0, high);
        map.SizeFlagsVertical = Control.SizeFlags.ShrinkBegin;
        Page(Texts[NewWords.Title], parts);
        var beside = rows.Select(row => row.Holder).OfType<Control>().FirstOrDefault() ?? more;
        cards.ForEach(card => (card.Holder.FocusNeighborRight, card.Holder.FocusNeighborBottom) = (beside.GetPath(), begin.GetPath()));
        Show();

        // Later than the page, which gives the keyboard to its first button.
        cards.Single(card => card.IsChosen).Hold();
    }

    // The surprise has the color of the menu, because the page does not tell the people.
    private static Color ColorOf(string people) =>
        Enum.TryParse<Civilization>(people, out var civilization) && CivilizationKinds.Filled(civilization).Palette is { } palette ? new(palette.Band) : Style.Terracotta;

    private static Texture2D? PictureOf(string place)
    {
        var image = new Image();
        return RealPlaces.PictureOf(place) is { Length: > 0 } picture && image.LoadJpgFromBuffer(picture) == Error.Ok ? LandMap.Smooth(image) : null;
    }

    private static LineEdit NumberField()
    {
        var number = new LineEdit
        {
            Text = $"{(Session.Folder.Newest is null ? Session.FirstMap : Other())}",
            MaxLength = 9,
            Alignment = HorizontalAlignment.Center,
            CustomMinimumSize = new(110, 0),
        };
        number.SetMeta(RobotKey, "setup.number");
        number.AddThemeFontSizeOverride("font_size", Style.Lead);
        number.AddThemeColorOverride("font_color", Style.Ink);
        number.AddThemeColorOverride("caret_color", Style.Ink);
        number.AddThemeStyleboxOverride("normal", Style.Box(Style.Paper, Style.Line));
        number.AddThemeStyleboxOverride("focus", Style.Box(new Color(1, 1, 1, 0), Style.BronzeDark, Style.Round, 2));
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
