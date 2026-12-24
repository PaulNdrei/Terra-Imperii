using System.Globalization;
using Godot;
using Terra.Game.Interface;
using Terra.Play.Cities;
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
    // The map takes the room that the other parts leave.
    private const float SmallestMap = 320;
    private const float LargestMap = 500;
    private const float BesideMap = 670;
    private const float AboveAndBelowMap = 260;
    private const float AboutHeight = 44;
    private const int LandsInView = 7;
    private const int LandGap = 6;

    protected void ShowNew()
    {
        ShowTitle(false);
        var side = Mathf.Clamp(Mathf.Min(_all.Size.X - BesideMap, _all.Size.Y - AboveAndBelowMap), SmallestMap, LargestMap);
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
        Texture2D? newLand = null;
        map.Finished += (land, picture) =>
        {
            if (land.Place.Length == 0)
            {
                newLand = picture;
            }
        };

        var about = Centered(Style.Paragraph("", side, 14));
        about.CustomMinimumSize = new(side, AboutHeight);
        var other = Choice("menu.other-map", () => number.Text = $"{Other(MapOf(number.Text))}", 16);
        other.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
        var ofNumber = Style.Column(6, Style.Row(12, Middle(Style.Text(Texts["menu.map"], 17)), number), Style.Paragraph(Texts["menu.new.help"], SetupRow.Width, 14, Style.SoftInk));
        var ofPlace = Style.Paragraph(Texts["place.sources"], SetupRow.Width, 14, Style.SoftInk);
        List<SetupRow> rows = [.. setup.Choices.Where(choice => choice.Part != SetupPart.Map).Select(choice => new SetupRow(setup, choice, Texts))];
        SetupRow[] Rows(SetupPart part) => [.. rows.Where(row => setup.Choices.Single(choice => choice.Key == row.Key).Part == part)];

        var behind = Style.Column(8, [.. Rows(SetupPart.More), ofNumber, ofPlace]);
        behind.Visible = false;
        StoneButton more = null!;
        more = Choice("setup.more", () => (behind.Visible, more.Text) = (!behind.Visible, Texts[behind.Visible ? "setup.more" : "setup.less"]), 16);
        more.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;

        var (begin, back) = (new StoneButton("menu.begin", Texts[NewWords.Begin], Start, 26, true), Choice("menu.back", () => Go(ShowFirst)));
        (begin.CustomMinimumSize, back.CustomMinimumSize) = (new(320, 0), new(160, 0));

        void Show()
        {
            var isNew = setup[GameSetup.Place] == GameSetup.NewLand;
            // The small picture would tell what the large one hides. The cards of the real Earth keep theirs: everybody can know it.
            cards[0].Picture = Choices().Vision.IsMapKnown ? newLand : null;
            cards.ForEach(card => card.IsChosen = card.Place == setup[GameSetup.Place]);
            about.Text = Texts[$"place.{setup[GameSetup.Place]}.help"];
            (ofNumber.Visible, ofPlace.Visible) = (isNew, !isNew);

            // It keeps its room, so the page never moves under the mouse.
            (other.Modulate, other.Disabled) = (isNew ? Colors.White : Colors.Transparent, !isNew);
            other.FocusMode = isNew ? Control.FocusModeEnum.All : Control.FocusModeEnum.None;
            other.MouseDefaultCursorShape = isNew ? Control.CursorShape.PointingHand : Control.CursorShape.Arrow;
            map.Mine = ColorOf(setup[GameSetup.People]);
            map.Refresh();
            var isFull = map.Room is { } room && room < setup.NeighborCount;
            foreach (var row in rows.Except(Rows(SetupPart.Neighbor)))
            {
                row.Refresh(CityFlag.Ours(map.Mine.ToHtml(false)), !isFull || row.Key != GameSetup.Neighbors ? null
                    : map.Room == 0 ? Texts["setup.neighbors.no-room"] : Texts["setup.neighbors.room", map.Room!.Value]);
            }

            // Each row keeps its place, so the page never moves under the mouse.
            foreach (var (place, row) in Rows(SetupPart.Neighbor).Index())
            {
                row.Refresh(CityFlag.Of(place));
                row.Show(place < setup.NeighborCount, map.Room is null || place < map.Room);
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

        var lands = new ScrollContainer
        {
            CustomMinimumSize = new(LandCard.Width + (cards.Count > LandsInView ? 12 : 0), ((LandCard.Height + LandGap) * Math.Min(cards.Count, LandsInView)) - LandGap),
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            FollowFocus = true,
        };
        lands.AddChild(Style.Column(LandGap, [.. cards]));
        var last = Style.Row(12, back, begin);
        last.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
        Page(Texts[NewWords.Title], Style.Row(20, lands, Style.Column(8, map, about, other), Style.Column(8, [.. Rows(SetupPart.City), Style.Column(3, [.. Rows(SetupPart.Neighbor)]), more, behind])), last);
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
            CustomMinimumSize = new(150, 0),
        };
        number.SetMeta(RobotKey, "setup.number");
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
