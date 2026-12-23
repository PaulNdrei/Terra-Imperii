using Godot;
using Terra.Game.Play;
using Terra.Play.Build;
using Terra.Play.Orders;
using Terra.Play.Selections;
using Terra.Play.Words;
using Terra.Sim.Buildings;

namespace Terra.Game.Interface;

/// <summary>The buttons at the bottom right: the commands of the selection, or the menu of buildings in a grid.</summary>
internal sealed partial class CommandCard : MarblePlate
{
    private const float Slot = 66;

    private readonly PlayState _play;
    private readonly IconStudio _studio;
    private readonly Dictionary<char, SlotButton> _buttons = [];
    private string _shape = "";

    public CommandCard(PlayState play, IconStudio studio)
        : base(true, 9, 5)
    {
        (_play, _studio) = (play, studio);
        play.KeyUsed += key =>
        {
            if (_buttons.TryGetValue(key, out var button) && IsInstanceValid(button))
            {
                button.Flash();
            }
        };
    }

    public CommandCard()
        : this(null!, null!)
    {
    }

    private Texts Texts => _play.Texts;

    public void Refresh()
    {
        var isMenu = _play.Mode is Mode.Menu or Mode.Placing or Mode.Replacing;
        var commands = isMenu ? [] : Commands.Shared(_play.World, _play.Selection.Active(_play.World));
        var shape = $"{isMenu}|{_play.Mode == Mode.Replacing}|{string.Join(',', commands)}";
        if (shape != _shape)
        {
            _shape = shape;
            _buttons.Clear();
            Style.Clear(this);
            AddChild(isMenu ? Menu() : Row(commands));
        }
        foreach (var (key, button) in _buttons)
        {
            button.IsActive = (_play.Mode == Mode.Placing && BuildMenu.Of(key) == _play.Type)
                || (_play.Mode == Mode.GivingWork && !isMenu && key == Commands.Key(Command.GiveWork));
        }
        ResetSize();
        var screen = GetViewportRect().Size;
        Position = new(screen.X - Size.X - 14, screen.Y - Size.Y - 14);
    }

    private VBoxContainer Menu()
    {
        var isChange = _play.Mode == Mode.Replacing;
        var grid = Style.Quiet(new GridContainer { Columns = BuildMenu.Columns });
        grid.AddThemeConstantOverride("h_separation", 6);
        grid.AddThemeConstantOverride("v_separation", 6);
        foreach (var key in BuildMenu.Keys.Take(BuildMenu.Entries.Max(entry => BuildMenu.Keys.IndexOf(entry.Key)) + 1))
        {
            if (BuildMenu.Of(key) is not { } type || (isChange && !Replacing.CanBecome(type)))
            {
                grid.AddChild(Style.Quiet(new Control { CustomMinimumSize = new(Slot, Slot) }));
                continue;
            }
            var button = new SlotButton(Slot, $"{key}", () => _play.Choose(type), _studio.Of(type)) { Tip = () => TipOf(type, key) };
            _buttons[key] = button;
            grid.AddChild(button);
        }

        // The last corner of the grid closes the menu.
        grid.AddChild(Style.Quiet(new Control { CustomMinimumSize = new(Slot, Slot) }));
        grid.AddChild(new SlotButton(Slot, "Esc", () => _play.SetMode(Mode.Normal), sign: Sign.Close) { Tip = () => new(Texts["command.close"], Key: "Esc") });
        return Style.Column(6, Style.Text(Texts[isChange ? "command.replace" : "command.build"], 17, Style.TerracottaDark, true), grid);
    }

    private Tip TipOf(BuildingType type, char key)
    {
        var copies = 1;
        var fits = "";
        if (_play.Mode == Mode.Replacing)
        {
            var change = _play.Change(type);
            copies = Math.Max(1, change.Fits.Count);
            fits = change.Fits.Count == 0 && change.Refused.Count > 0
                ? Texts[Response.KeyOf(change.Refused[0].Reason)]
                : Texts["replace.fits", change.Fits.Count, change.Fits.Count + change.Refused.Count];
        }
        var missing = BuildMenu.Missing(_play.World, type, copies);
        var recipe = BuildingWords.Recipe(Texts, type);
        return new(
            Texts[$"building.{type}"],
            Texts[$"about.{type}"] + (recipe is null ? "" : $"\n{recipe}"),
            Texts["price", BuildingWords.Price(Texts, BuildingKinds.Of(type).Cost)],
            fits.Length > 0 ? fits : missing.Total > 0 ? Texts["missing", BuildingWords.Price(Texts, missing)] : "",
            $"{key}");
    }

    private HBoxContainer Row(IReadOnlyList<Command> commands)
    {
        var row = Style.Row(6);
        foreach (var command in commands)
        {
            var key = Commands.Key(command);
            var button = new SlotButton(Slot, $"{key}", () => _play.Do(command), sign: Enum.Parse<Sign>($"{command}"))
            {
                Tip = () => new(Texts[$"command.{command}"], Texts[$"command.{command}.help"], Key: $"{key}"),
            };
            _buttons[key] = button;
            row.AddChild(button);
        }
        var build = new SlotButton(Slot, "B", _play.ToggleMenu, _studio.Of(BuildingType.Hut)) { Tip = () => new(Texts["command.build"], Texts["command.build.help"], Key: "B") };
        _buttons['B'] = build;
        row.AddChild(build);
        return row;
    }
}
