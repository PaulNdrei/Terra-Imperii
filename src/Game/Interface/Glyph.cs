using Godot;

namespace Terra.Game.Interface;

internal enum Sign
{
    None,
    Pause,
    Slow,
    Middle,
    Fast,
    Person,
    Free,
    Idle,
    Build,
    Close,
    GiveWork,
    LeaveJob,
    PutDown,
    ShowWorkers,
    BuildAnother,
    CancelSite,
    Replace,
    Demolish,
    KeepBuilding,
    Center,
    TakeControl,
    Warning,
    Done,
}

/// <summary>A small drawing for a button. It is made of lines, so it is sharp at each size.</summary>
internal sealed partial class Glyph : Control
{
    private Sign _sign;
    private Color _color = Style.Ink;

    public Glyph()
        : this(Sign.None)
    {
    }

    public Glyph(Sign sign, float size = 22, Color? color = null)
    {
        (_sign, _color) = (sign, color ?? Style.Ink);
        CustomMinimumSize = new(size, size);
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
        SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public Sign Sign
    {
        get => _sign;
        set
        {
            _sign = value;
            QueueRedraw();
        }
    }

    public Color Color
    {
        get => _color;
        set
        {
            _color = value;
            QueueRedraw();
        }
    }

    // All drawings use a square from 0 to 24.
    public override void _Draw()
    {
        var unit = Mathf.Min(Size.X, Size.Y) / 24;
        DrawSetTransform((Size - (Vector2.One * 24 * unit)) / 2, 0, Vector2.One * unit);
        switch (_sign)
        {
            case Sign.Pause:
                Fill(new(6, 5), new(10, 5), new(10, 19), new(6, 19));
                Fill(new(14, 5), new(18, 5), new(18, 19), new(14, 19));
                break;
            case Sign.Slow:
                Arrow(8);
                break;
            case Sign.Middle:
                Arrow(4);
                Arrow(11);
                break;
            case Sign.Fast:
                Arrow(1);
                Arrow(8);
                Arrow(15);
                break;
            case Sign.Person:
                Head(12, 7.2f);
                Body(12);
                break;
            case Sign.Free:
                Head(9, 7.2f);
                Body(9);
                Line(2, new(18, 9), new(18, 17));
                Line(2, new(14.5f, 13), new(21.5f, 13));
                break;
            case Sign.Idle:
                Head(9.5f, 9);
                Body(9.5f, 2);
                Line(1.8f, new(15, 4), new(20, 4), new(15, 10), new(20, 10));
                break;
            case Sign.Build:
                Hammer();
                break;
            case Sign.Close or Sign.CancelSite:
                Line(2.8f, new(6, 6), new(18, 18));
                Line(2.8f, new(18, 6), new(6, 18));
                break;
            case Sign.Replace:
                DrawArc(new(12, 12), 7.5f, Mathf.Pi * 1.1f, Mathf.Pi * 1.85f, 20, _color, 2.4f, true);
                DrawArc(new(12, 12), 7.5f, Mathf.Pi * 0.1f, Mathf.Pi * 0.85f, 20, _color, 2.4f, true);
                Fill(new(16.5f, 10.5f), new(22, 10.5f), new(20, 5));
                Fill(new(7.5f, 13.5f), new(2, 13.5f), new(4, 19));
                break;
            case Sign.Demolish:
                // A broken house.
                Fill(new(3, 21), new(3, 11), new(8, 6), new(10.5f, 10), new(8.5f, 13), new(11, 16), new(9, 21));
                Fill(new(14, 21), new(15.5f, 17), new(13.5f, 14), new(16, 10.5f), new(20, 12.5f), new(20, 21));
                break;
            case Sign.KeepBuilding:
                House(12, 11);
                break;
            case Sign.GiveWork:
                Hammer();
                Line(2, new(17, 14), new(17, 21));
                Line(2, new(13.5f, 17.5f), new(20.5f, 17.5f));
                break;
            case Sign.LeaveJob:
                Line(2, new(12, 4), new(5, 4), new(5, 20), new(12, 20));
                Line(2.4f, new(10, 12), new(20, 12));
                Line(2.4f, new(16, 7.5f), new(20.5f, 12), new(16, 16.5f));
                break;
            case Sign.PutDown:
                Line(2.4f, new(12, 3), new(12, 13));
                Line(2.4f, new(7.5f, 9), new(12, 13.5f), new(16.5f, 9));
                Line(2.4f, new(4, 19), new(20, 19));
                break;
            case Sign.ShowWorkers:
                Head(8, 8);
                Body(8, 1);
                Head(16.5f, 8);
                Body(16.5f, 1);
                break;
            case Sign.BuildAnother:
                House(9, 11);
                Line(2.2f, new(19, 4), new(19, 11));
                Line(2.2f, new(15.5f, 7.5f), new(22.5f, 7.5f));
                break;
            case Sign.Center:
                DrawArc(new(12, 12), 6, 0, Mathf.Tau, 32, _color, 2, true);
                DrawCircle(new(12, 12), 2.1f, _color, true, -1, true);
                foreach (var way in (Vector2[])[Vector2.Up, Vector2.Down, Vector2.Left, Vector2.Right])
                {
                    Line(2, new Vector2(12, 12) + (way * 6), new Vector2(12, 12) + (way * 10));
                }
                break;
            case Sign.TakeControl:
                // An eye.
                Line(2, new(2, 12), new(6, 7.6f), new(12, 5.8f), new(18, 7.6f), new(22, 12), new(18, 16.4f), new(12, 18.2f), new(6, 16.4f), new(2, 12));
                DrawCircle(new(12, 12), 3.6f, _color, true, -1, true);
                break;
            case Sign.Warning:
                DrawCircle(new(12, 12), 9, _color, true, -1, true);
                DrawLine(new(12, 6.5f), new(12, 13.5f), Style.Marble, 2.6f, true);
                DrawCircle(new(12, 17), 1.6f, Style.Marble, true, -1, true);
                break;
            case Sign.Done:
                Line(3, new(5, 12.5f), new(10, 17.5f), new(19.5f, 6.5f));
                break;
        }
    }

    private void Fill(params Vector2[] points)
    {
        DrawColoredPolygon(points, _color);
        DrawPolyline([.. points, points[0]], _color, 0.8f, true);
    }

    private void Line(float width, params Vector2[] points) => DrawPolyline(points, _color, width, true);

    private void Arrow(float x) => Fill(new(x, 6), new(x + 8, 12), new(x, 18));

    private void Head(float x, float y) => DrawCircle(new(x, y), 3.7f, _color, true, -1, true);

    private void Body(float x, float down = 0) =>
        Fill(new(x - 5.6f, 20.5f), new(x - 4.8f, 14 + down), new(x - 2.2f, 12 + down), new(x + 2.2f, 12 + down), new(x + 4.8f, 14 + down), new(x + 5.6f, 20.5f));

    private void Hammer()
    {
        Line(2.6f, new(5, 20), new(13.5f, 9.5f));
        Fill(new(9, 6.4f), new(12.4f, 3), new(20.4f, 9.6f), new(17, 13.2f));
    }

    private void House(float x, float y)
    {
        Fill(new(x - 7, y), new(x, y - 6), new(x + 7, y));
        Fill(new(x - 5, y + 1.6f), new(x + 5, y + 1.6f), new(x + 5, y + 9), new(x - 5, y + 9));
    }
}
