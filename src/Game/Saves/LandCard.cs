using Godot;
using Terra.Game.Interface;
using Terra.Play.Setup;
using Terra.Play.Words;

namespace Terra.Game.Saves;

/// <summary>One land of the list on the page of a new game: a small drawn map, and its name.</summary>
internal sealed partial class LandCard : PanelContainer
{
    public const float Width = 206;
    public const float Height = 58;

    private const float Edge = 5;
    private const float PictureSide = Height - (2 * Edge);

    private readonly StoneButton _button;
    private readonly TextureRect _picture;
    private readonly Panel _frame = Style.Quiet(new Panel());
    private bool _wasPressed;

    public LandCard()
        : this(GameSetup.NewLand, Shell.Language.Texts, () => { })
    {
    }

    /// <param name="place">The name of the map, or "new".</param>
    /// <param name="texts">The words of the player.</param>
    /// <param name="begin">Starts the game here.</param>
    public LandCard(string place, Texts texts, Action begin)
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
            else if ((input.IsActionPressed("ui_up", true) ? -1 : input.IsActionPressed("ui_down", true) ? 1 : 0) is var step and not 0 && Moved?.Invoke(step) == true)
            {
                _button.AcceptEvent();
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
        var plate = Style.Quiet(new PanelContainer());
        plate.AddThemeStyleboxOverride("panel", Style.Box(Style.MarbleShade, Style.Bronze, 0, 0));
        plate.AddChild(_picture);
        var name = Style.Text(texts[$"place.{place}"], 18, Style.TerracottaDark, true);
        name.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        var inside = Style.Quiet(new MarginContainer());
        foreach (var side in (string[])["left", "right", "top", "bottom"])
        {
            inside.AddThemeConstantOverride($"margin_{side}", (int)Edge);
        }
        inside.AddChild(Style.Row(10, plate, name));
        AddChild(inside);
        var box = Style.Box(Colors.Transparent, Style.Terracotta, 6, 4);
        box.DrawCenter = false;
        _frame.AddThemeStyleboxOverride("panel", box);
        AddChild(_frame);
        IsChosen = false;
    }

    /// <summary>The player chose this card, with the mouse or with the keys.</summary>
    public event Action? Chosen;

    /// <summary>An arrow goes to the card before (-1) or after (1). It is false at the end of the list.</summary>
    public event Func<int, bool>? Moved;

    /// <summary>A click was meant for another page.</summary>
    public event Action? Strayed;

    public string Place { get; }

    public Texture2D? Picture
    {
        get => _picture.Texture;
        set => _picture.Texture = value;
    }

    /// <summary>The keyboard comes back only to the chosen card, so a way through the page never changes the choice.</summary>
    public bool IsChosen
    {
        get => _frame.Visible;
        set => (_frame.Visible, _button.FocusMode) = (value, value ? FocusModeEnum.All : FocusModeEnum.Click);
    }

    /// <summary>The part of the card that has the keyboard.</summary>
    public Control Holder => _button;

    /// <summary>Gives the keyboard to this card.</summary>
    public void Hold() => _button.CallDeferred(Control.MethodName.GrabFocus);
}
