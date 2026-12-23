using Godot;
using Terra.Game.Interface;
using Terra.Game.Shell;
using Terra.Play.Maps;
using Terra.Play.Words;
using Terra.Sim.Terrain;

namespace Terra.Game.Saves;

/// <summary>One land of the page of a new city: its picture from above, its name and the life there.</summary>
internal sealed partial class LandCard : PanelContainer
{
    public const float Width = 176;
    public const float Height = 292;
    public const float Gap = 10;

    private const float Edge = 7;
    private const float PictureSide = Width - (2 * Edge);

    // A player who types a number does not want a land for each digit.
    private const double Patience = 0.3;

    private readonly StoneButton _button;
    private readonly TextureRect _picture;
    private readonly Panel _frame = Style.Quiet(new Panel());
    private Func<ulong>? _number;
    private ulong? _shown;
    private ulong _wanted;
    private double _waited;
    private bool _isPainting;
    private bool _wasPressed;

    public LandCard()
        : this("new", Language.Texts, () => { })
    {
    }

    /// <param name="place">The name of the map, or "new".</param>
    /// <param name="texts">The words of the player.</param>
    /// <param name="begin">Starts the city here.</param>
    /// <param name="picture">The land from above, as a JPG.</param>
    public LandCard(string place, Texts texts, Action begin, byte[]? picture = null)
    {
        Place = place;
        CustomMinimumSize = new(Width, Height);
        AddThemeStyleboxOverride("panel", new StyleBoxEmpty());
        _button = new StoneButton($"menu.place.{place}", "", () => { });
        _button.FocusEntered += () => Chosen?.Invoke();
        _button.GuiInput += input =>
        {
            var isTwice = input is InputEventMouseButton { DoubleClick: true, ButtonIndex: MouseButton.Left };
            if (isTwice && !_wasPressed)
            {
                // The first click of a double click on "New game" opened this page. The second one chooses nothing.
                _button.AcceptEvent();
                Strayed?.Invoke();
                return;
            }
            _wasPressed |= input is InputEventMouseButton { Pressed: true, DoubleClick: false, ButtonIndex: MouseButton.Left };
            if (input.IsActionPressed("ui_accept") || isTwice)
            {
                _button.AcceptEvent();
                begin();
            }
            else if ((input.IsActionPressed("ui_left", true) ? -1 : input.IsActionPressed("ui_right", true) ? 1 : 0) is var step and not 0)
            {
                _button.AcceptEvent();
                Moved?.Invoke(step);
            }
        };
        AddChild(_button);

        _picture = Style.Quiet(new TextureRect
        {
            CustomMinimumSize = new(PictureSide, PictureSide),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered,
            TextureFilter = TextureFilterEnum.LinearWithMipmaps,
        });
        var image = new Image();
        if (picture is { Length: > 0 } && image.LoadJpgFromBuffer(picture) == Error.Ok)
        {
            _picture.Texture = Smooth(image);
        }
        var plate = Style.Quiet(new PanelContainer());
        plate.AddThemeStyleboxOverride("panel", Style.Box(Style.MarbleShade, Style.Bronze, 0, 0));
        plate.AddChild(_picture);
        var name = Style.Text(texts[$"place.{place}"], 18, Style.TerracottaDark, true);
        var about = Style.Paragraph(texts[$"place.{place}.help"], PictureSide, 14);
        foreach (var label in (Label[])[name, about])
        {
            label.HorizontalAlignment = HorizontalAlignment.Center;
        }
        var inside = Style.Quiet(new MarginContainer());
        foreach (var side in (string[])["left", "right", "top", "bottom"])
        {
            inside.AddThemeConstantOverride($"margin_{side}", (int)Edge);
        }
        inside.AddChild(Style.Column(4, plate, name, about));
        AddChild(inside);
        _frame.AddThemeStyleboxOverride("panel", Frame());
        AddChild(_frame);
        IsChosen = false;
    }

    /// <summary>The player chose this card, with the mouse or with the keys.</summary>
    public event Action? Chosen;

    /// <summary>An arrow goes to the card before (-1) or after (1).</summary>
    public event Action<int>? Moved;

    /// <summary>A click was meant for another page.</summary>
    public event Action? Strayed;

    public string Place { get; }

    /// <summary>The keyboard comes back only to the chosen card, so a way through the page never changes the choice.</summary>
    public bool IsChosen
    {
        get => _frame.Visible;
        set => (_frame.Visible, _button.FocusMode) = (value, value ? FocusModeEnum.All : FocusModeEnum.Click);
    }

    /// <summary>What the arrow down reaches from here.</summary>
    public Control Below
    {
        set => _button.FocusNeighborBottom = value.GetPath();
    }

    /// <summary>Gives the keyboard to this card.</summary>
    public void Hold() => _button.CallDeferred(Control.MethodName.GrabFocus);

    /// <summary>The picture follows a number, and shows the land that the player gets with it.</summary>
    public void ShowLand(Func<ulong> number) => (_number, _wanted, _waited) = (number, number(), Patience);

    public override void _Process(double delta)
    {
        if (_number is null)
        {
            return;
        }
        var now = _number();
        (_wanted, _waited) = now == _wanted ? (now, _waited + delta) : (now, 0);

        // The old land is pale while the new one is not ready.
        var clear = _shown == now ? 1f : 0.35f;
        _picture.Modulate = new(1, 1, 1, Mathf.MoveToward(_picture.Modulate.A, clear, (float)delta * 4));
        if (_shown != now && _waited >= Patience && !_isPainting)
        {
            _ = Paint(now);
        }
    }

    // The land needs about half a second, so another thread makes it.
    private async Task Paint(ulong number)
    {
        _isPainting = true;
        try
        {
            var pixels = await Task.Run(() => LandPainter.Paint(NewGame.Create(number, []), RealPlaces.PictureSide));
            if (IsInstanceValid(this) && IsInsideTree())
            {
                _picture.Texture = Smooth(ImageOf(pixels));
                _shown = number;
            }
        }
        catch (Exception error)
        {
            // The card stays without its picture, and the player can still start.
            GD.PushWarning($"The land {number} was not painted: {error}");
            _shown = number;
        }
        finally
        {
            _isPainting = false;
        }
    }

    public static Image ImageOf(byte[] pixels) =>
        Image.CreateFromData(RealPlaces.PictureSide, RealPlaces.PictureSide, false, Image.Format.Rgb8, pixels);

    // Without the smaller copies, a coast shows steps on a small screen.
    private static ImageTexture Smooth(Image image)
    {
        image.GenerateMipmaps();
        return ImageTexture.CreateFromImage(image);
    }

    private static StyleBoxFlat Frame()
    {
        var box = Style.Box(Colors.Transparent, Style.Terracotta, 6, 4);
        box.DrawCenter = false;
        return box;
    }
}
