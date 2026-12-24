using Godot;
using Terra.Game.Interface;
using Terra.Play.Cities;
using Terra.Play.Setup;
using Terra.Play.Words;

namespace Terra.Game.Saves;

/// <summary>
/// One choice on the page of a new game: its name, the option with an arrow at each side, and a sentence about it. The
/// arrows of the keyboard change it too. A choice with one option is only words. The row of a neighbor is small: its flag
/// says which city it is, and it has no sentence.
/// </summary>
internal sealed partial class SetupRow : VBoxContainer
{
    public const float Width = 330;
    private const float OptionWidth = 150;

    // The row of a neighbor has no title, so all words fit.
    private const float SmallOptionWidth = 205;

    // The sentence has always the same room, so the page never moves under the mouse.
    private const float HelpHeight = 60;

    private readonly GameSetup _setup = null!;
    private readonly SetupChoice _choice = null!;
    private readonly Texts _texts = null!;
    private readonly FlagSign? _flag;
    private readonly StoneButton? _option;
    private readonly Label _help = null!;
    private readonly Label _only = null!;

    public SetupRow()
    {
    }

    public SetupRow(GameSetup setup, SetupChoice choice, Texts texts)
    {
        (_setup, _choice, _texts) = (setup, choice, texts);
        Style.Quiet(this);
        AddThemeConstantOverride("separation", 4);
        var isSmall = choice.Part == SetupPart.Neighbor;
        var title = Style.Text(isSmall ? "" : texts[$"setup.{choice.Topic}"], 19, Style.TerracottaDark, true);
        title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        title.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        var row = Style.Row(6);
        row.CustomMinimumSize = new(Width, 0);
        if (isSmall || choice.Key == GameSetup.People)
        {
            row.AddChild(_flag = new FlagSign(CityFlag.Of(0), 26));
        }
        row.AddChild(title);
        _only = Style.Text("", 19, Style.Ink, true);
        var height = isSmall ? 34 : 40;
        _only.CustomMinimumSize = new(0, height);
        _only.VerticalAlignment = VerticalAlignment.Center;
        row.AddChild(_only);
        if (choice.Options.Count > 1)
        {
            _only.Visible = false;
            _option = new($"menu.setup.{choice.Key}", "", () => Turn(1), 18) { CustomMinimumSize = new(isSmall ? SmallOptionWidth : OptionWidth, height), ClipText = true };
            _option.GuiInput += input =>
            {
                if ((input.IsActionPressed("ui_left", true) ? -1 : input.IsActionPressed("ui_right", true) ? 1 : 0) is var step and not 0)
                {
                    _option.AcceptEvent();
                    Turn(step);
                }
            };
            row.AddChild(Arrow("before", "‹", -1));
            row.AddChild(_option);
            row.AddChild(Arrow("next", "›", 1));
        }
        AddChild(row);
        _help = Style.Paragraph("", Width, 14, Style.SoftInk);
        _help.CustomMinimumSize = new(Width, HelpHeight);
        if (!isSmall)
        {
            AddChild(_help);
        }
    }

    /// <summary>The player chose another option.</summary>
    public event Action? Changed;

    public string Key => _choice.Key;

    /// <summary>The part that the keyboard can reach, or null when there is nothing to choose.</summary>
    public Control? Holder => _option;

    /// <summary>For a robot: `neighbor=none`.</summary>
    public bool Shows(string option) => option == $"{_choice.Key}={_setup[_choice.Key]}";

    /// <summary>Shows the option of this moment.</summary>
    /// <param name="flag">The flag of the city, for a row that has one.</param>
    /// <param name="help">Another sentence than the one of the option.</param>
    public void Refresh(CityFlag? flag, string? help = null)
    {
        _only.Text = _setup.NameOf(_choice, _texts);
        _help.Text = help ?? _setup.HelpOf(_choice, _texts);
        if (_option is not null)
        {
            _option.Text = _only.Text;
        }
        if (_flag is not null && flag is not null)
        {
            _flag.Flag = flag;
        }
    }

    /// <summary>A city that the player does not want has an empty row. One with no room on the land is pale.</summary>
    public void Show(bool isWanted, bool hasRoom)
    {
        Modulate = !isWanted ? Colors.Transparent : new(1, 1, 1, hasRoom ? 1 : 0.35f);
        MouseBehaviorRecursive = isWanted ? MouseBehaviorRecursiveEnum.Inherited : MouseBehaviorRecursiveEnum.Disabled;
        _option?.FocusMode = isWanted ? FocusModeEnum.All : FocusModeEnum.None;
    }

    private StoneButton Arrow(string name, string sign, int step) =>
        new($"menu.setup.{_choice.Key}.{name}", sign, () => Turn(step), 18) { FocusMode = FocusModeEnum.None };

    private void Turn(int step)
    {
        _setup.Turn(_choice, step);
        Changed?.Invoke();
    }
}
