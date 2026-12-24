using Godot;
using Terra.Game.Interface;
using Terra.Play.Maps;
using Terra.Play.Maps.Drawing;
using Terra.Play.Setup;
using Terra.Play.Words;
using Terra.Sim.Terrain;

namespace Terra.Game.Saves;

/// <summary>The large map on the page of a new game: the land drawn on papyrus, and a mark where each city starts.</summary>
internal sealed partial class LandMap : PanelContainer
{
    // The names of the cities.
    private const int Letters = 21;
    private const int Outline = 4;

    // The pixels of a mark, for a large screen, and its side on the page.
    private const int MarkPixels = 192;
    private const float MarkSide = 44;

    // A player who types a number does not want a land for each digit.
    private const double Patience = 0.3;

    // How much of a change happens in a second.
    private const float Speed = 4;
    private const float Pale = 0.35f;

    // Null is a land that failed, or a sheet that nobody made.
    private readonly Dictionary<Key, LandPreview?> _lands = [];
    private readonly Dictionary<(Key Land, MapStyle Style), Texture2D?> _sheets = [];
    private readonly Dictionary<(Color Color, MapStyle Style), Texture2D?> _marks = [];
    private readonly TextureRect _before = Sheet();
    private readonly TextureRect _picture = Sheet();
    private readonly Control _flags;
    private readonly Texts _texts;
    private readonly Func<GameChoices> _wish;
    private (Key Land, MapStyle Style)? _shown;
    private Key _wanted;
    private double _waited = Patience;
    private bool _isPainting;
    private bool _isOpening;

    public LandMap()
        : this(0, Shell.Language.Texts, () => GameChoices.Land(0))
    {
    }

    /// <param name="side">The length of each side.</param>
    /// <param name="texts">The words of the player.</param>
    /// <param name="wish">The choices of this moment.</param>
    public LandMap(float side, Texts texts, Func<GameChoices> wish)
    {
        (_texts, _wish) = (texts, wish);
        CustomMinimumSize = new(side, side);

        // The sheet has its own worn edge and its shadow, so it needs no frame.
        AddThemeStyleboxOverride("panel", new StyleBoxEmpty());
        _flags = Style.Quiet(new Control());
        _flags.Draw += DrawMarks;
        AddChild(_before);
        AddChild(_picture);
        AddChild(_flags);
    }

    /// <summary>A land is ready, with the small picture of a new one for its card.</summary>
    public event Action<GameChoices, Texture2D?>? Finished;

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

    /// <summary>How the people of the first city draw a map.</summary>
    public MapStyle Hand { get; set; }

    /// <summary>The land of this moment has room for another city. It is true until the land is ready.</summary>
    public bool HasRoom => Now is not { } land || land.Neighbor is not null;

    private LandPreview? Now => _lands.GetValueOrDefault(KeyOf(_wish()));

    public override void _Process(double delta)
    {
        var wish = _wish();
        var key = KeyOf(wish);
        (_wanted, _waited) = key == _wanted ? (key, _waited + delta) : (key, _shown is null || wish.Place.Length > 0 ? Patience : 0);
        if (_sheets.GetValueOrDefault((key, Hand)) is { } sheet)
        {
            Show((key, Hand), sheet);
        }

        // The old sheet is pale while the new one is not ready.
        var step = (float)delta * Speed;
        _picture.Modulate = new(1, 1, 1, Mathf.MoveToward(_picture.Modulate.A, _shown == (key, Hand) ? 1 : Pale, step));
        if (_picture.Modulate.A >= 1)
        {
            _before.Texture = null;
        }
        var hasMarks = _shown?.Land == key && _lands.GetValueOrDefault(key) is not null && MarkOf(Mine) is not null && MarkOf(Style.Neighbor) is not null;
        _flags.Modulate = new(1, 1, 1, hasMarks ? Mathf.MoveToward(_flags.Modulate.A, 1, step) : 0);

        var isReady = IsReady(wish);
        if (!_isPainting && !isReady && _waited >= Patience)
        {
            _ = Paint(wish, Hand);
        }
        else if (!_isPainting && isReady && Later?.Invoke() is { } later && !IsReady(later))
        {
            _ = Paint(later, Hand);
        }
        if (!_isOpening && RealPlaces.Names.OrderByDescending(name => name == wish.Place).FirstOrDefault(name => !_sheets.ContainsKey((new(name, 0), Hand))) is { } place)
        {
            _ = Open(place, Hand);
        }
    }

    /// <summary>The neighbor came or went.</summary>
    public void Refresh() => _flags.QueueRedraw();

    // The new sheet comes over the old one. A quick player waits for the end of the last change, so nothing jumps.
    private void Show((Key Land, MapStyle Style) key, Texture2D texture)
    {
        if (_shown == key || _before.Texture is not null)
        {
            return;
        }
        if (_picture.Texture is not null)
        {
            (_before.Texture, _before.Modulate) = (_picture.Texture, _picture.Modulate);
        }
        // The marks stay when only the style is another one.
        _flags.Modulate = _shown?.Land == key.Land ? _flags.Modulate : Colors.Transparent;
        (_picture.Texture, _picture.Modulate, _shown) = (texture, Colors.Transparent, key);
        _flags.QueueRedraw();
    }

    // A real place has its sheets in the game already, so only its cities wait for the land.
    private bool IsReady(GameChoices wish) => _lands.ContainsKey(KeyOf(wish)) && (wish.Place.Length > 0 || _sheets.ContainsKey((KeyOf(wish), Hand)));

    // To open a sheet takes longer than a frame, so another thread does it.
    private async Task Open(string place, MapStyle style)
    {
        _isOpening = true;
        try
        {
            var image = await Task.Run(() => Opened(RealPlaces.MapOf(place, style)));
            if (IsInstanceValid(this) && IsInsideTree())
            {
                _sheets[(new(place, 0), style)] = TextureOf(image);
            }
        }
        finally
        {
            _isOpening = false;
        }
    }

    // The land needs about a second, and each style of it a part of one. Another thread does both.
    private async Task Paint(GameChoices wish, MapStyle style)
    {
        _isPainting = true;
        var key = KeyOf(wish);
        var known = _lands.GetValueOrDefault(key);
        try
        {
            var (land, large, small) = await Task.Run(() =>
            {
                var land = known ?? LandPreview.Of(wish);
                return wish.Place.Length > 0 ? (land, null, null) : (land, Smooth(ImageOf(land.Drawing.Large(style))), Smooth(ImageOf(land.Drawing.Small(style))));
            });
            if (IsInstanceValid(this) && IsInsideTree())
            {
                Keep(key, land, style, large);
                Finished?.Invoke(wish, TextureOf(small));
            }
        }
        catch (Exception error)
        {
            // The page stays without the picture, and the player can still start.
            GD.PushWarning($"The land {key} was not drawn: {error}");
            if (IsInstanceValid(this) && IsInsideTree())
            {
                Keep(key, known, style, null);
            }
        }
        finally
        {
            _isPainting = false;
        }
    }

    private void Keep(Key key, LandPreview? land, MapStyle style, Image? sheet)
    {
        if (key.Place.Length == 0)
        {
            // Each number is another land, so only the last one stays in the memory.
            foreach (var old in _lands.Keys.Where(old => old.Place.Length == 0 && old != key).ToArray())
            {
                _lands.Remove(old);
                Enum.GetValues<MapStyle>().ToList().ForEach(each => _sheets.Remove((old, each)));
            }
            _sheets[(key, style)] = TextureOf(sheet);
        }
        _lands[key] = land;
        _flags.QueueRedraw();
    }

    private void DrawMarks()
    {
        if (Now is not { } land)
        {
            return;
        }
        var side = _flags.Size.X;
        var paper = new Color(LandDrawing.PaperOf(Hand));
        List<(Spot Spot, Color Color, string Name)> cities = [(land.Mine, Mine, _texts["setup.people"])];
        if (land.Neighbor is { } other)
        {
            cities.Add((other, Style.Neighbor, _texts["setup.neighbor"]));
        }

        // The mark of the player also leaves room for a neighbor that is not there, so it never moves when one comes.
        var places = MarkPlaces.Of(
            [.. cities.Select(city => (city.Spot.East * side, city.Spot.South * side, Math.Ceiling((double)Style.Title.GetStringSize(city.Name, HorizontalAlignment.Left, -1, Letters).X) + (2 * Outline)))],
            side,
            land.Drawing.Room);
        var shown = cities.Zip(places).Take(_wish().Neighbor is null ? 1 : cities.Count).ToArray();
        foreach (var (city, place) in shown)
        {
            if (place.IsBeside)
            {
                DrawWay(new((float)(city.Spot.East * side), (float)(city.Spot.South * side)), place, city.Color, paper);
            }
        }
        foreach (var (city, place) in shown)
        {
            if (MarkOf(city.Color) is not { } mark)
            {
                continue;
            }
            _flags.DrawTextureRect(mark, new((float)place.X - (MarkSide / 2), (float)place.Y - (MarkSide * CityMark.FootShare), MarkSide, MarkSide), false);
            var at = new Vector2((float)place.Name.Left + Outline, (float)place.Name.Bottom - 7);
            _flags.DrawStringOutline(Style.Title, at, city.Name, HorizontalAlignment.Left, -1, Letters, 2 * Outline, paper);
            _flags.DrawString(Style.Title, at, city.Name, HorizontalAlignment.Left, -1, Letters, Style.Ink);
        }
    }

    // A dot on the true place, and a fine line from there to the mark.
    private void DrawWay(Vector2 from, MarkPlace place, Color color, Color paper)
    {
        // The mark comes later, so it covers the end of the line.
        var to = new Vector2((float)place.X, (float)(place.Mark.Top + place.Mark.Bottom) / 2);
        var dot = (float)MarkPlaces.Dot;
        _flags.DrawLine(from, to, paper, 3.5f, true);
        _flags.DrawLine(from, to, Style.Ink, 1.3f, true);
        _flags.DrawCircle(from, dot + 1.5f, paper, true, -1, true);
        _flags.DrawCircle(from, dot, Style.Ink, true, -1, true);
        _flags.DrawCircle(from, dot - 1.2f, color, true, -1, true);
    }

    // Null until another thread has drawn it. The marks and the names wait for each other.
    private Texture2D? MarkOf(Color color)
    {
        if (!_marks.TryGetValue((color, Hand), out var mark))
        {
            _marks[(color, Hand)] = null;
            _ = DrawMark(color, Hand);
        }
        return mark;
    }

    private async Task DrawMark(Color color, MapStyle style)
    {
        var image = await Task.Run(() => Smooth(ImageOf(CityMark.Draw(MarkPixels, color.ToHtml(false), style))));
        if (IsInstanceValid(this) && IsInsideTree())
        {
            _marks[(color, style)] = TextureOf(image);
            _flags.QueueRedraw();
        }
    }

    /// <summary>The picture of a WebP file with its smaller copies, or null for no file.</summary>
    public static Image? Opened(byte[] file)
    {
        var image = new Image();
        return file.Length > 0 && image.LoadWebpFromBuffer(file) == Error.Ok ? Smooth(image) : null;
    }

    public static ImageTexture? TextureOf(Image? image) => image is null ? null : ImageTexture.CreateFromImage(image);

    /// <summary>The picture of a drawn sheet.</summary>
    public static Image ImageOf(byte[] pixels) =>
        (int)Math.Sqrt(pixels.Length / 4) is var side ? Image.CreateFromData(side, side, false, Image.Format.Rgba8, pixels) : new();

    // Without the smaller copies, a coast shows steps on a small screen.
    private static Image Smooth(Image image)
    {
        image.GenerateMipmaps();
        return image;
    }

    private static TextureRect Sheet() => Style.Quiet(new TextureRect
    {
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered,
        TextureFilter = TextureFilterEnum.LinearWithMipmaps,
    });

    private static Key KeyOf(GameChoices choices) => new(choices.Place, choices.Number);

    private readonly record struct Key(string Place, ulong Number);
}
