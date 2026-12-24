using Godot;
using Terra.Game.Interface;
using Terra.Play.Setup;
using Terra.Play.Words;
using Terra.Sim.Terrain;

namespace Terra.Game.Saves;

/// <summary>The large map on the page of a new game: the land from above, and a flag where each city starts.</summary>
internal sealed partial class LandMap : PanelContainer
{
    // A large screen shows the map larger than the units of the interface.
    private const int MostPixels = 640;

    // The names of the flags.
    private const int Letters = 17;
    private const int Outline = 3;

    private static readonly Color Stone = new("e9e2d2");

    // The part of the land that the first people see.
    private const float KnownPart = 0.09f;

    // A player who types a number does not want a land for each digit.
    private const double Patience = 0.3;

    private readonly Dictionary<(string Place, ulong Number), Painted> _painted = [];
    private readonly TextureRect _picture;
    private readonly Control _flags;
    private readonly ShaderMaterial _paper = new() { Shader = GD.Load<Shader>("res://Saves/unknown_land.gdshader") };
    private readonly Texts _texts;
    private readonly Func<GameChoices> _wish;
    private readonly Func<string, Texture2D?> _first;
    private (string, ulong)? _shown;
    private (string, ulong) _wanted;
    private double _waited = Patience;
    private bool _isPainting;

    public LandMap()
        : this(0, Shell.Language.Texts, () => GameChoices.Land(0), _ => null)
    {
    }

    /// <param name="side">The length of each side.</param>
    /// <param name="texts">The words of the player.</param>
    /// <param name="wish">The choices of this moment.</param>
    /// <param name="first">The finished picture of a real place. It shows until the land itself is ready.</param>
    public LandMap(float side, Texts texts, Func<GameChoices> wish, Func<string, Texture2D?> first)
    {
        (_texts, _wish, _first) = (texts, wish, first);
        CustomMinimumSize = new(side, side);
        AddThemeStyleboxOverride("panel", Border());
        _picture = Style.Quiet(new TextureRect
        {
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered,
            TextureFilter = TextureFilterEnum.LinearWithMipmaps,
        });
        _picture.Material = _paper;
        AddChild(_picture);
        _flags = Style.Quiet(new Control());
        _flags.Draw += DrawFlags;
        AddChild(_flags);
    }

    /// <summary>A land is ready.</summary>
    public event Action<GameChoices, Texture2D>? Finished;

    /// <summary>Another land that gets its picture when nothing else waits. Its card in the list shows it.</summary>
    public Func<GameChoices>? Later { get; init; }

    /// <summary>The color of the first city.</summary>
    public Color Mine
    {
        get;
        set
        {
            field = value;
            _flags.QueueRedraw();
        }
    }

    /// <summary>The land of this moment has room for another city. It is true until the land is ready.</summary>
    public bool HasRoom => Now is not { } now || now.Land.Neighbor is not null;

    private Painted? Now => _painted.GetValueOrDefault(KeyOf(_wish()));

    public override void _Process(double delta)
    {
        var wish = _wish();
        var key = KeyOf(wish);
        (_wanted, _waited) = key == _wanted ? (key, _waited + delta) : (key, _shown is null || wish.Place.Length > 0 ? Patience : 0);
        if (_painted.TryGetValue(key, out var painted))
        {
            Show(key, painted.Texture);
        }
        else if (wish.Place.Length > 0 && _first(wish.Place) is { } first)
        {
            Show(key, first);
        }

        // The old land is pale while the new one is not ready.
        var (clear, flags) = (_shown == key ? 1f : 0.35f, painted is null ? 0f : 1f);
        _picture.Modulate = new(1, 1, 1, Mathf.MoveToward(_picture.Modulate.A, clear, (float)delta * 4));
        _flags.Modulate = new(1, 1, 1, painted is null ? 0 : Mathf.MoveToward(_flags.Modulate.A, flags, (float)delta * 5));
        if (painted is null && _waited >= Patience && !_isPainting)
        {
            _ = Paint(wish);
        }
        else if (painted is not null && !_isPainting && Later?.Invoke() is { } later && !_painted.ContainsKey(KeyOf(later)))
        {
            _ = Paint(later);
        }
    }

    /// <summary>The neighbor came or went, or the player chose another view.</summary>
    public void Refresh()
    {
        _flags.QueueRedraw();
        Cover();
    }

    // On a map to explore, the player knows only the land around the first huts. Nothing covers a land that is not ready,
    // because it is pale and has no flag.
    private void Cover()
    {
        var isHidden = !_wish().Vision.IsMapKnown;
        _paper.SetShaderParameter("known", isHidden ? Now is { } now ? new Vector3((float)now.Land.Mine.East, (float)now.Land.Mine.South, KnownPart) : Vector3.Zero : new Vector3(0, 0, -1));
    }

    private void Show((string, ulong) key, Texture2D texture)
    {
        if (_picture.Texture == texture && _shown == key)
        {
            return;
        }
        (_picture.Texture, _shown) = (texture, key);
        Cover();
        _flags.QueueRedraw();
    }

    // The land needs about half a second, so another thread makes it.
    private async Task Paint(GameChoices wish)
    {
        _isPainting = true;
        var key = KeyOf(wish);
        try
        {
            var land = await Task.Run(() => LandPreview.Of(wish, MostPixels));
            if (IsInstanceValid(this) && IsInsideTree())
            {
                // Each number is another land, so only the last one stays in the memory.
                foreach (var old in _painted.Keys.Where(old => old.Place.Length == 0 && key.Place.Length == 0).ToArray())
                {
                    _painted.Remove(old);
                }
                var texture = Smooth(ImageOf(land.Side, [.. land.Pixels]));
                _painted[key] = new(land, texture);
                Finished?.Invoke(wish, texture);
            }
        }
        catch (Exception error)
        {
            // The page stays without the picture, and the player can still start.
            GD.PushWarning($"The land {key} was not painted: {error}");
            if (IsInstanceValid(this) && IsInsideTree())
            {
                _painted[key] = new(new(0, [], default, null, []), new ImageTexture());
            }
        }
        finally
        {
            _isPainting = false;
        }
    }

    private void DrawFlags()
    {
        if (Now is not { Land.Pixels.Count: > 0 } now)
        {
            return;
        }
        // On a map to explore, the paper is still empty there.
        var from = new Vector2((float)now.Land.Mine.East, (float)now.Land.Mine.South);
        foreach (var zone in now.Land.Zones.Where(zone => _wish().Vision.IsMapKnown || from.DistanceTo(new((float)zone.Spot.East, (float)zone.Spot.South)) < KnownPart))
        {
            DrawZone(new Vector2((float)zone.Spot.East, (float)zone.Spot.South) * _flags.Size, 0.8f + (0.4f * Mathf.Clamp(zone.Units / 4_000f, 0, 1)));
        }
        List<(Spot Spot, Color Color, string Name)> cities = [(now.Land.Mine, Mine, _texts["setup.people"])];
        // Our people do not know yet where the others live.
        if (_wish() is { Neighbor: not null, Vision.IsAbsolute: true } && now.Land.Neighbor is { } other)
        {
            cities.Insert(0, (other, Style.Neighbor, _texts["setup.neighbor"]));
        }
        Vector2 FootOf(Spot spot) => new Vector2((float)spot.East, (float)spot.South) * _flags.Size;
        var names = FlagNames.Of(
            [.. cities.Select(city => ((double)FootOf(city.Spot).X, (double)FootOf(city.Spot).Y, (double)Style.Title.GetStringSize(city.Name, HorizontalAlignment.Left, -1, Letters).X + (2 * Outline)))],
            _flags.Size.X);
        foreach (var city in cities)
        {
            DrawFlag(FootOf(city.Spot), city.Color);
        }

        // After all flags, so nothing covers a name.
        foreach (var (city, name) in cities.Zip(names))
        {
            var at = new Vector2((float)name.Left + Outline, (float)name.Bottom - 5);
            _flags.DrawStringOutline(Style.Title, at, city.Name, HorizontalAlignment.Left, -1, Letters, 2 * Outline, Style.Marble);
            _flags.DrawString(Style.Title, at, city.Name, HorizontalAlignment.Left, -1, Letters, Style.Ink);
        }
    }

    // Three rocks, as on an old map. A large zone has larger ones.
    private void DrawZone(Vector2 at, float size)
    {
        foreach (var (left, width, height) in ((float, float, float)[])[(-9, 10, 9), (0, 10, 7), (-5, 11, 13)])
        {
            Vector2[] rock = [new(left, 5), new(left + (width * 0.3f), 5 - height), new(left + (width * 0.7f), 7 - height), new(left + width, 5)];
            Vector2[] shape = [.. rock.Select(corner => at + (corner * size))];
            _flags.DrawColoredPolygon(shape, Stone);
            _flags.DrawPolyline([.. shape, shape[0]], Style.BronzeDark, 1.4f, true);
        }
    }

    // The foot of the pole is the exact place. `FlagNames.FlagAt` knows the size.
    private void DrawFlag(Vector2 foot, Color color)
    {
        var top = foot - new Vector2(0, 30);
        _flags.DrawCircle(foot, 6.5f, Style.Marble, true, -1, true);
        _flags.DrawCircle(foot, 4.5f, color, true, -1, true);
        _flags.DrawLine(foot, top, Style.Marble, 5, true);
        _flags.DrawLine(foot, top, Style.BronzeDark, 2.5f, true);
        Vector2[] cloth = [top, top + new Vector2(24, 2), top + new Vector2(18, 8), top + new Vector2(24, 14), top + new Vector2(0, 16)];
        _flags.DrawColoredPolygon(cloth, color);
        _flags.DrawPolyline([.. cloth, cloth[0]], Style.Marble, 1.5f, true);
    }

    public static Image ImageOf(int side, byte[] pixels) => Image.CreateFromData(side, side, false, Image.Format.Rgb8, pixels);

    // Without the smaller copies, a coast shows steps on a small screen.
    public static ImageTexture Smooth(Image image)
    {
        image.GenerateMipmaps();
        return ImageTexture.CreateFromImage(image);
    }

    private static (string Place, ulong Number) KeyOf(GameChoices choices) => (choices.Place, choices.Number);

    private static StyleBoxFlat Border()
    {
        var box = Style.Box(Style.MarbleShade, Style.Bronze, 4, 3);
        box.SetContentMarginAll(3);
        return box;
    }

    private sealed record Painted(LandPreview Land, Texture2D Texture);
}
