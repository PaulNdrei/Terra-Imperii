using Godot;
using Terra.Game.Interface;
using Terra.Play.History;
using Terra.Play.Words;
using Terra.Sim.History;

namespace Terra.Game.History;

/// <summary>
/// One chart, drawn with lines and polygons. Each line has its own color, dashes and dots, so it needs no red and green.
/// The marks of large events stand above it. The values of a moment are in the tip.
/// </summary>
internal sealed partial class ChartView : Control
{
    private const float Left = 34;
    private const float Right = 8;
    private const float Legend = 20;
    private const float MarkHigh = 14;
    private const float Below = 18;
    private const float WidestBar = 22;
    private const float DotsUntil = 20;
    private const float NearMark = 9;
    private const float Between = 9;
    private const float EdgeLetters = 9;
    private const float LineShare = 0.58f;
    private const int Letters = 13;

    private readonly Texts? _texts;
    private Chart? _chart;
    private LifeSheet? _sheet;
    private float _over = -1;

    public ChartView()
    {
    }

    public ChartView(Texts texts, float wide, float high)
    {
        _texts = texts;
        CustomMinimumSize = new(wide, high);
        TipLayer.For(this, Tip);
        MouseExited += () => Point(-1);
    }

    private Rect2 Plot => new(Left, Legend + MarkHigh, Size.X - Left - Right, Size.Y - Legend - MarkHigh - Below);

    // With both, the bars have the lower part.
    private Rect2 LinePlot => new(Plot.Position, Plot.Size.X, _chart!.Bars.Count == 0 ? Plot.Size.Y : (Plot.Size.Y - Between) * LineShare);

    private Rect2 BarPlot => _chart!.Lines.Count == 0 ? Plot : new(Plot.Position.X, LinePlot.End.Y + Between, Plot.Size.X, Plot.End.Y - LinePlot.End.Y - Between);

    public void Show(Chart chart, LifeSheet sheet)
    {
        (_chart, _sheet) = (chart, sheet);
        QueueRedraw();
    }

    public override void _GuiInput(InputEvent @event)
    {
        if (@event is InputEventMouseMotion move)
        {
            Point(move.Position.X);
        }
    }

    public override void _Draw()
    {
        if (_chart is null || _sheet is null)
        {
            return;
        }
        var scale = default(ChartScale);
        if (_chart.Bars.Count > 0)
        {
            scale = ChartScale.OfBars(BarPlot, _chart, _sheet.From, _sheet.To);
            DrawGround(scale, BarPlot);
            DrawBars(scale, true);
            DrawBars(scale, false);
        }
        if (_chart.Lines.Count > 0)
        {
            scale = ChartScale.OfLines(LinePlot, _chart, _sheet.From, _sheet.To);
            DrawGround(scale, LinePlot);
            foreach (var line in _chart.Lines.Reverse())
            {
                DrawPoints(scale, line);
            }
        }
        DrawAxis(scale);
        DrawMarks(scale);
        DrawLegend();
        if (_over >= 0)
        {
            var x = scale.X(Nearest(scale));
            DrawLine(new(x, Plot.Position.Y), new(x, Plot.End.Y), Style.SoftInk, 1);
        }
    }

    private void Point(float x)
    {
        _over = x;
        QueueRedraw();
    }

    private IEnumerable<long> Moments => _chart!.Lines.Select(line => line.Points).Concat(_chart.Bars.Select(bars => bars.Steps)).First().Select(point => point.At);

    // A bar stands between two moments, and it belongs to the second one.
    private long Nearest(ChartScale scale)
    {
        var over = scale.At(_over);
        return _chart!.Bars.Count == 0 ? Moments.MinBy(at => Math.Abs(at - over)) : Moments.Where(at => at >= over).DefaultIfEmpty(Moments.Last()).First();
    }

    private Tip Tip()
    {
        if (_chart is null || _sheet is null || _over < 0)
        {
            return new(_chart?.Title ?? "");
        }
        var scale = ChartScale.OfBars(Plot, _chart, _sheet.From, _sheet.To);
        var at = Nearest(scale);
        var lines = _chart.Lines.Select(line => $"{line.Name}: {Number(line.Points.First(point => point.At == at).Value)}")
            .Concat(_chart.Bars.Select(bars => $"{bars.Name}: {bars.Steps.FirstOrDefault(step => step.At >= at).Value}"));
        var over = _over;
        var marks = _sheet.Marks.Where(mark => over >= scale.X(mark.At) - NearMark && over <= scale.X(mark.Until) + NearMark).Select(mark => mark.Text);
        return new(CityWords.Date(_texts!, at), string.Join('\n', lines), string.Join('\n', marks));
    }

    private string Number(int value) => _chart!.Unit == 1 ? $"{value}".Replace('-', '−') : CityWords.Days(_texts!, value);

    private void DrawGround(ChartScale scale, Rect2 plot)
    {
        DrawStyleBox(Style.Box(new Color(Style.Paper, 0.75f), new Color(Style.Bronze, 0.45f), 4, 1), plot.Grow(1));
        foreach (var value in (int[])[scale.High, (scale.High + scale.Low) / 2, 0, scale.Low])
        {
            var y = scale.Y(value);
            var isZero = value == 0;
            DrawLine(new(plot.Position.X, y), new(plot.End.X, y), new Color(Style.Bronze, isZero ? 0.8f : 0.28f), 1);

            // The words stay inside the plot, because another one begins below it.
            var isCrowded = isZero && scale.Low < 0 && plot.End.Y - y < 2 * EdgeLetters;
            if ((value == scale.High || value == scale.Low || isZero) && !isCrowded)
            {
                Write($"{Math.Abs(value) / _chart!.Unit * (value < 0 && plot == LinePlot ? -1 : 1)}".Replace('-', '−'), new(0, value == scale.High ? y + EdgeLetters : value == scale.Low ? y : y + 4), HorizontalAlignment.Right, Left - 5);
            }
        }
    }

    private void DrawAxis(ChartScale scale)
    {
        var free = 0f;
        foreach (var word in _sheet!.Axis)
        {
            var x = scale.X(word.At);
            DrawLine(new(x, Plot.End.Y), new(x, Plot.End.Y + 4), Style.Bronze, 1);
            var wide = Wide(word.Text);

            // The first and the last season can be short, and two words never cover each other.
            if (x + 2 >= free && x + 2 + wide <= Size.X)
            {
                Write(word.Text, new(x + 2, Size.Y - 3), HorizontalAlignment.Left, -1);
                free = x + 2 + wide + 8;
            }
        }
    }

    private void DrawBars(ChartScale scale, bool isUp)
    {
        var all = _chart!.Bars.Where(bars => bars.IsUp == isUp).ToArray();
        for (var i = 1; i < (all.Length == 0 ? 0 : all[0].Steps.Count); i++)
        {
            var (from, to) = (scale.X(all[0].Steps[i - 1].At), scale.X(all[0].Steps[i].At));
            var wide = Mathf.Clamp(to - from - 3, 1, WidestBar);
            var middle = (from + to) / 2;
            var edge = 0;
            foreach (var bars in all)
            {
                var value = bars.Steps[i].Value;
                if (value <= 0)
                {
                    continue;
                }
                var (near, far) = (scale.Y(isUp ? edge : -edge), scale.Y(isUp ? edge + value : -edge - value));
                var bar = new Rect2(middle - (wide / 2), Mathf.Min(near, far), wide, Mathf.Max(1.5f, Mathf.Abs(near - far) - 1));
                DrawRect(bar, new Color(Style.Lines[bars.Look], 0.85f));
                Hatch(bar, bars.Look);
                edge += value;
            }
        }
    }

    // The second and the fourth have light lines inside, so the bars differ without their color too.
    private void Hatch(Rect2 bar, int look)
    {
        if (look % 2 == 0 || bar.Size.Y < 4)
        {
            return;
        }
        for (var y = bar.Position.Y + 2; y < bar.End.Y - 1; y += 4)
        {
            DrawLine(new(bar.Position.X, y), new(bar.End.X, y), new Color(Style.Paper, 0.7f), 1);
        }
    }

    private void DrawPoints(ChartScale scale, Line line)
    {
        Vector2[] points = [.. line.Points.Select(point => new Vector2(scale.X(point.At), scale.Y(point.Value)))];
        var color = Style.Lines[line.Look];
        if (points.Length > 1)
        {
            Dashes(points, line.Look, color);
        }
        foreach (var point in points.Length <= DotsUntil ? points[..^1] : [])
        {
            Dot(point, line.Look, color, 2.4f);
        }
        Dot(points[^1], line.Look, Style.Paper, 5.5f);
        Dot(points[^1], line.Look, color, 4);
    }

    private void Dashes(Vector2[] points, int look, Color color)
    {
        float[] dash = look switch { 0 => [], 1 => [9, 4], 2 => [2.5f, 3.5f], _ => [10, 3, 2.5f, 3] };
        if (dash.Length == 0)
        {
            DrawPolyline(points, color, 2.2f, true);
            return;
        }
        var (part, left) = (0, dash[0]);
        for (var i = 1; i < points.Length; i++)
        {
            var (at, end) = (points[i - 1], points[i]);
            while (at.DistanceTo(end) is var rest and > 0.01f)
            {
                var next = rest <= left ? end : at.MoveToward(end, left);
                if (part % 2 == 0)
                {
                    DrawLine(at, next, color, 2.2f, true);
                }
                left -= at.DistanceTo(next);
                at = next;
                if (left <= 0.01f)
                {
                    part = (part + 1) % dash.Length;
                    left = dash[part];
                }
            }
        }
    }

    private void Dot(Vector2 at, int look, Color color, float size)
    {
        switch (look)
        {
            case 0:
                DrawCircle(at, size, color, true, -1, true);
                break;
            case 1:
                DrawRect(new Rect2(at - (Vector2.One * size * 0.9f), Vector2.One * size * 1.8f), color);
                break;
            case 2:
                DrawColoredPolygon([at + new Vector2(0, -size * 1.2f), at + new Vector2(size * 1.15f, size * 0.85f), at + new Vector2(-size * 1.15f, size * 0.85f)], color);
                break;
            default:
                DrawColoredPolygon([at + new Vector2(0, -size * 1.3f), at + new Vector2(size * 1.3f, 0), at + new Vector2(0, size * 1.3f), at + new Vector2(-size * 1.3f, 0)], color);
                break;
        }
    }

    // A trouble is a band over its whole time. A building is a small house at its moment.
    private void DrawMarks(ChartScale scale)
    {
        var free = float.MinValue;
        foreach (var mark in _sheet!.Marks.OrderBy(mark => mark.Kind == MarkKind.Built).ThenBy(mark => mark.At))
        {
            var (from, to) = (scale.X(mark.At), scale.X(mark.Until));
            var y = Legend + (MarkHigh / 2);
            if (mark.Kind != MarkKind.Built)
            {
                DrawRect(new Rect2(from, Plot.Position.Y, Mathf.Max(2, to - from), Plot.Size.Y), new Color(mark.Kind == MarkKind.Hunger ? Style.Bad : Style.Neighbor, 0.13f));
                Sign(mark.Kind, new((from + to) / 2, y));
                continue;
            }
            DrawLine(new(from, Plot.Position.Y), new(from, Plot.End.Y), new Color(Style.SoftInk, 0.3f), 1);

            // In a long time, many houses share one place. The tip names all of them.
            if (from - free >= 11)
            {
                Sign(mark.Kind, new(from, y));
                free = from;
            }
        }
    }

    private void Sign(MarkKind kind, Vector2 at)
    {
        switch (kind)
        {
            case MarkKind.Built:
                DrawColoredPolygon([at + new Vector2(-5.5f, 0), at + new Vector2(0, -5), at + new Vector2(5.5f, 0)], Style.SoftInk);
                DrawRect(new Rect2(at + new Vector2(-3.8f, 0.5f), new(7.6f, 5)), Style.SoftInk);
                break;
            case MarkKind.Hunger:
                // An empty bowl.
                DrawArc(at + new Vector2(0, -2), 5.5f, 0, Mathf.Pi, 14, Style.Bad, 2, true);
                DrawLine(at + new Vector2(-6.5f, -2), at + new Vector2(6.5f, -2), Style.Bad, 2, true);
                break;
            default:
                // A flake of snow.
                for (var i = 0; i < 3; i++)
                {
                    var way = Vector2.FromAngle(i * Mathf.Pi / 3) * 6;
                    DrawLine(at - way, at + way, Style.Neighbor, 1.8f, true);
                }
                break;
        }
    }

    // One line needs no legend, because the title names it.
    private void DrawLegend()
    {
        var x = 2f;
        if (_chart!.Lines.Count + _chart.Bars.Count < 2)
        {
            return;
        }
        foreach (var line in _chart.Lines)
        {
            Dashes([new(x, 9), new(x + 22, 9)], line.Look, Style.Lines[line.Look]);
            Dot(new(x + 11, 9), line.Look, Style.Lines[line.Look], 3.2f);
            x = Label(line.Name, x + 26);
        }
        foreach (var bars in _chart.Bars)
        {
            var box = new Rect2(x, 3, 11, 12);
            DrawRect(box, new Color(Style.Lines[bars.Look], 0.85f));
            Hatch(box, bars.Look);
            x = Label(bars.Name, x + 15);
        }
    }

    private float Label(string name, float x)
    {
        Write(name, new(x, 14), HorizontalAlignment.Left, -1);
        return x + Wide(name) + 10;
    }

    private void Write(string text, Vector2 at, HorizontalAlignment side, float width) =>
        DrawString(GetThemeDefaultFont(), at, text, side, width, Letters, Style.SoftInk);

    private float Wide(string text) => GetThemeDefaultFont().GetStringSize(text, HorizontalAlignment.Left, -1, Letters).X;
}
