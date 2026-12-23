using Godot;
using Terra.Game.Interface;
using Terra.Game.Play;
using Terra.Play.History;
using Terra.Play.Keys;
using Terra.Play.Words;

namespace Terra.Game.History;

/// <summary>
/// The page about the life of the city: four pages of charts, each with a sentence above it. The time goes on, and the
/// player still sees the city beside it.
/// </summary>
internal sealed partial class LifePanel : MarblePlate
{
    private const float LeastTop = 62;
    private const float Side = 14;
    private const float Half = 348;
    private const float Gap = 18;
    private const float Whole = (2 * Half) + Gap;
    private const float LowChart = 176;
    private const float HighChart = 210;
    private const ulong Milliseconds = 500;

    private readonly PlayState _play;
    private readonly List<(Label Sentence, ChartView View)> _charts = [];
    private VBoxContainer? _rows;
    private VBoxContainer? _problems;
    private Label? _beginning;
    private (LifePage Page, LifeTime Time, int Charts, Texts Texts)? _built;
    private string? _shape;
    private ulong _looked;

    public LifePanel(PlayState play)
        : base(true, 14, 9)
    {
        _play = play;
        Visible = false;
    }

    public LifePanel()
        : this(null!)
    {
    }

    private Texts Texts => _play.Texts;

    /// <summary>Changes the words and the lines in place, so a chart under the mouse stays the same one.</summary>
    public void Refresh()
    {
        if (_play.Mode == Mode.Leading && _play.IsLifeOpen)
        {
            _play.ClosePages();
        }
        var isNew = _play.IsLifeOpen && !Visible;
        Visible = _play.IsLifeOpen;
        if (!Visible)
        {
            return;
        }
        var isOther = _built is not { } built || built.Page != _play.LifePage || built.Time != _play.LifeTime;
        if (isNew || isOther || Time.GetTicksMsec() - _looked >= Milliseconds)
        {
            _looked = Time.GetTicksMsec();
            Show(LifeWords.Of(_play.World, Texts, _play.LifePage, _play.LifeTime), isOther);
        }
        ResetSize();
        var screen = GetViewportRect().Size;
        var top = Mathf.Max(LeastTop, TopBar.End + 6);
        Scale = Vector2.One * Mathf.Min(1, Mathf.Min((screen.X - (2 * Side)) / Size.X, (screen.Y - top - 6) / Size.Y));

        // Always the same place, so the buttons do not move away from the mouse when the page changes.
        Position = new(Side, top);
    }

    private void Show(LifeSheet sheet, bool isOther)
    {
        if (isOther)
        {
            _built = (_play.LifePage, _play.LifeTime, sheet.Charts.Count, Texts);
            _shape = null;
            Build(sheet);
        }
        foreach (var (chart, (sentence, view)) in sheet.Charts.Zip(_charts))
        {
            sentence.Text = chart.Sentence;
            sentence.AddThemeColorOverride("font_color", chart.Level == Level.Good ? Style.Ink : Style.Of(chart.Level));
            view.Show(chart, sheet);
        }
        _beginning!.Text = sheet.Beginning;
        _beginning.Visible = sheet.Beginning.Length > 0;
        var shape = string.Join('|', sheet.Rows.Concat(sheet.Problems).Select(row => $"{row.Value} {row.Text} {row.Level} {string.Join(',', row.Things)} {row.Notice}"));
        if (shape != _shape)
        {
            _shape = shape;
            FillRows(sheet);
        }
    }

    private void Build(LifeSheet sheet)
    {
        Style.Clear(this);
        _charts.Clear();
        _rows = null;
        var page = Style.Column(8, Head(), Times());
        page.AddChild(_beginning = Style.Paragraph("", Whole, 13, Style.SoftInk));
        page.AddChild(Style.Quiet(new HSeparator()));
        var grid = Style.Quiet(new GridContainer { Columns = 2 });
        grid.AddThemeConstantOverride("h_separation", (int)Gap);
        grid.AddThemeConstantOverride("v_separation", 8);
        foreach (var chart in sheet.Charts)
        {
            grid.AddChild(Block(chart, sheet.Charts.Count > 2 ? LowChart : HighChart));
        }
        if (sheet.RowsTitle.Length > 0)
        {
            grid.AddChild(Wide(Style.Column(5, Style.Text(sheet.RowsTitle, 19, Style.Ink, true), _rows = Style.Column(3))));
        }
        page.AddChild(grid);
        page.AddChild(Style.Quiet(new HSeparator()));
        page.AddChild(_problems = Style.Column(3));
        AddChild(page);
    }

    private HBoxContainer Head()
    {
        var title = Style.Text(Texts["life.title"], 24, Style.TerracottaDark, true);
        title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        var close = new SlotButton(28, "", _play.ToggleLife, sign: Sign.Close) { Tip = () => new(Texts["command.close"], Key: Texts.KeyOf(KeyActions.Life)) };
        close.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        return Style.Row(10, new Glyph(Sign.Chart, 30, Style.TerracottaDark), title, close);
    }

    // The pages on the left, and the time on the right.
    private HBoxContainer Times()
    {
        var row = Style.Row(6);
        foreach (var page in Enum.GetValues<LifePage>())
        {
            row.AddChild(new StoneButton($"life.page.{page}", Texts[$"life.page.{page}"], () => _play.OpenLife(page), 15) { Name = $"Life{page}", IsActive = page == _play.LifePage, FocusMode = FocusModeEnum.None });
        }
        row.AddChild(Style.Quiet(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill }));
        foreach (var time in Enum.GetValues<LifeTime>())
        {
            row.AddChild(new StoneButton($"life.time.{time}", Texts[$"life.time.{time}"], () => _play.LifeTime = time, 13) { Name = $"Time{time}", IsActive = time == _play.LifeTime, FocusMode = FocusModeEnum.None, SizeFlagsVertical = SizeFlags.ShrinkCenter });
        }
        return row;
    }

    private VBoxContainer Block(Chart chart, float high)
    {
        var sentence = Style.Paragraph(chart.Sentence, Half, 14);

        // Two lines always have their place, so a longer sentence does not move the chart.
        sentence.CustomMinimumSize = new(Half, 40);
        sentence.VerticalAlignment = VerticalAlignment.Top;
        var view = new ChartView(Texts, Half, high) { Name = $"Chart{chart.Name}" };
        _charts.Add((sentence, view));
        return Wide(Style.Column(2, Style.Text(chart.Title, 19, Style.Ink, true), sentence, view));
    }

    // The words above can need more room than two charts, and then both columns share it.
    private static VBoxContainer Wide(VBoxContainer column)
    {
        column.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        return column;
    }

    private void FillRows(LifeSheet sheet)
    {
        if (_rows is not null)
        {
            Style.Clear(_rows);
        }
        Style.Clear(_problems!);
        foreach (var (row, number) in sheet.Rows.Select((row, number) => (row, number)))
        {
            var value = Style.Text(row.Value, 14, Style.Of(row.Level));
            value.CustomMinimumSize = new(42, 0);
            value.HorizontalAlignment = HorizontalAlignment.Right;
            _rows?.AddChild(Click(Style.Row(9, value, Style.Paragraph(row.Text, Half - 78, 14)), row, $"LifeRow{number}"));
        }
        if (sheet.Problems.Count == 0)
        {
            _problems!.AddChild(Style.Row(8, new Glyph(Sign.Done, 18, Style.Good), Style.Text(Texts["life.no-problems"], 14, Style.SoftInk)));
            return;
        }
        foreach (var (row, number) in sheet.Problems.Select((row, number) => (row, number)))
        {
            var sign = row.Level switch { Level.Bad => Sign.Danger, Level.Low => Sign.Warning, _ => Sign.News };
            _problems!.AddChild(Click(Style.Row(9, new Glyph(sign, 18, Style.Of(row.Level)), Style.Paragraph(row.Text, Whole - 56, 14)), row, $"LifeProblem{number}"));
        }
    }

    private WordButton Click(Control inside, LifeRow row, string name) =>
        TipLayer.For(new WordButton(inside, () => _play.Follow(row)) { Name = name }, () => new(row.Text, Texts["life.go"]));
}
