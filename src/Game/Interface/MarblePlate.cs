using Godot;
using Terra.Game.Land;
using Terra.Game.Shell;
using Terra.Play.Civilizations;

namespace Terra.Game.Interface;

/// <summary>
/// A plate of marble with a bronze border. Code draws it with lines and polygons, so it is sharp on each screen. A
/// large plate has a band of terracotta with a meander, the old pattern of Greek and Roman borders.
/// </summary>
internal partial class MarblePlate : PanelContainer
{
    private const float Band = 15;
    private const int RoomForNails = 11;
    private const float OpenSeconds = 0.16f;
    private const float CloseSeconds = 0.1f;
    private readonly bool _hasBand;
    private readonly bool _hasNails;
    private readonly int _seed;
    private readonly StyleBoxFlat _box;
    private Tween? _fade;

    public MarblePlate()
        : this(false)
    {
    }

    public MarblePlate(bool hasBand, int margin = 10, int seed = 0)
    {
        (_hasBand, _hasNails, _seed) = (hasBand, margin >= RoomForNails, seed);
        var plate = _box = Style.Box(Style.Marble, Style.BronzeDark, 6, 1);
        plate.ShadowColor = new Color(0.12f, 0.07f, 0.03f, 0.35f);
        plate.ShadowSize = 7;
        plate.ShadowOffset = new(0, 2);
        plate.SetContentMarginAll(margin);
        plate.ContentMarginTop = margin + (hasBand ? Band : 0);
        AddThemeStyleboxOverride("panel", plate);
        FocusMode = FocusModeEnum.None;
        ClipContents = false;
    }

    /// <summary>
    /// Opens or closes the plate with a short fade. A plate that begins closed is not visible, so it asks this and not
    /// `Visible`: a plate that closes is still on the screen for a moment, but it takes no click.
    /// </summary>
    public bool IsOpen
    {
        get;
        set
        {
            if (field == value)
            {
                return;
            }
            field = value;
            MouseBehaviorRecursive = value ? MouseBehaviorRecursiveEnum.Inherited : MouseBehaviorRecursiveEnum.Disabled;
            _fade?.Kill();
            _fade = CreateTween();
            if (value)
            {
                Modulate = Visible ? Modulate : Colors.Transparent;
                Visible = true;
                _fade.TweenProperty(this, "modulate", Colors.White, OpenSeconds);
                return;
            }
            _fade.TweenProperty(this, "modulate", new Color(1, 1, 1, 0), CloseSeconds);
            _fade.TweenCallback(Callable.From(() => Visible = false));
        }
    }

    /// <summary>The room between the frame and what stands at the left and the right end.</summary>
    public float Sides
    {
        set => (_box.ContentMarginLeft, _box.ContentMarginRight) = (value, value);
    }

    public override void _Draw()
    {
        var size = Size;
        Veins(size);
        Bevel(size);
        if (_hasBand && size.X > 40)
        {
            Pattern(size.X);
        }
    }

    // Soft gray lines go across the stone.
    private void Veins(Vector2 size)
    {
        var inner = new Rect2(3, 3, size.X - 6, size.Y - 6);
        DrawPolygon(
            [inner.Position + new Vector2(0, inner.Size.Y * 0.35f), new(inner.End.X, inner.Position.Y + (inner.Size.Y * 0.35f)), inner.End, new(inner.Position.X, inner.End.Y)],
            [new Color(Style.MarbleShade, 0), new Color(Style.MarbleShade, 0), new Color(Style.MarbleShade, 0.75f), new Color(Style.MarbleShade, 0.75f)]);
        for (var vein = 0; vein < 3 + (int)(size.X / 160); vein++)
        {
            var at = new Vector2(SoftNoise.Hash(vein, _seed, 400) * size.X, 4);
            var way = new Vector2(0.4f + SoftNoise.Hash(vein, _seed, 401), 1);
            List<Vector2> points = [];
            for (var i = 0; at.Y < size.Y - 4 && at.X > 4 && at.X < size.X - 4; i++)
            {
                points.Add(at);
                at += way.Rotated((SoftNoise.Hash(i, vein + (_seed * 9), 402) - 0.5f) * 1.5f) * 11;
            }
            if (points.Count > 1)
            {
                DrawPolyline([.. points], new Color(0.62f, 0.55f, 0.47f, 0.10f + (SoftNoise.Hash(vein, _seed, 403) * 0.10f)), 1.2f, true);
            }
        }
    }

    // Two bronze lines with a small gap, and a nail in each corner. A thin plate has no room for nails.
    private void Bevel(Vector2 size)
    {
        DrawLine(new(5, 1.5f), new(size.X - 5, 1.5f), new Color(1, 1, 1, 0.8f), 1);
        Outline(new Rect2(3.5f, 3.5f, size.X - 7, size.Y - 7), Style.Bronze, 1.4f);
        if (!_hasNails)
        {
            return;
        }
        foreach (var x in (float[])[8, size.X - 8])
        {
            foreach (var y in (float[])[8, size.Y - 8])
            {
                if (_hasBand && y < Band)
                {
                    continue;
                }
                DrawCircle(new(x, y), 2.2f, Style.BronzeDark, true, -1, true);
                DrawCircle(new(x - 0.4f, y - 0.5f), 1.5f, Style.BronzeLight, true, -1, true);
            }
        }
    }

    private void Outline(Rect2 at, Color color, float width) =>
        DrawPolyline([at.Position, new(at.End.X, at.Position.Y), at.End, new(at.Position.X, at.End.Y), at.Position], color, width, true);

    private void Pattern(float width)
    {
        switch (CityLook.Kind.Frame)
        {
            case Frame.Meander:
                Meander(width);
                break;
            default:
                throw new NotSupportedException($"{CityLook.Kind.Frame} has no drawing.");
        }
    }

    private void Meander(float width)
    {
        var band = new Rect2(4, 4, width - 8, Band - 1);
        DrawRect(band, Style.Terracotta);
        DrawLine(new(band.Position.X, band.End.Y), new(band.End.X, band.End.Y), Style.BronzeDark, 1.2f);
        DrawLine(new(band.Position.X, band.End.Y + 1.2f), new(band.End.X, band.End.Y + 1.2f), Style.BronzeLight, 1);
        const float unit = 2.5f;
        const float period = 6 * unit;
        var count = Mathf.FloorToInt((band.Size.X - 8) / period);
        var left = band.Position.X + ((band.Size.X - (count * period)) / 2);
        var (low, high) = (band.End.Y - 2.5f, band.Position.Y + 2.5f);
        List<Vector2> line = [new(left, low)];
        for (var i = 0; i < count; i++)
        {
            var x = left + (i * period);
            line.AddRange(
            [
                new(x, high), new(x + (4 * unit), high), new(x + (4 * unit), low - unit), new(x + (2 * unit), low - unit),
                new(x + (2 * unit), high + unit + 0.6f), new(x + (2 * unit), low - unit), new(x + (4 * unit), low - unit), new(x + (4 * unit), high),
                new(x + (5 * unit), high), new(x + (5 * unit), low), new(x + period, low),
            ]);
        }
        DrawPolyline([.. line], new Color(Style.Marble, 0.8f), 1.1f, true);
    }
}
