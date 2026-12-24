using Godot;
using Terra.Game.Interface;
using Terra.Game.Shell;
using Terra.Play.Keys;

namespace Terra.Game.Saves;

/// <summary>
/// The page of the keys, one group at a time. A click on an action waits for its new key. When the key has another use,
/// the page says which, and offers to swap both.
/// </summary>
internal abstract partial class MenuLayer
{
    private const int KeyColumns = 2;
    private const float KeyRowWidth = 400;
    private KeyGroup _keyGroup;

    /// <summary>The action that waits for its key.</summary>
    private KeyAction? _waiting;

    /// <summary>The action of the question about a swap.</summary>
    private KeyAction? _asked;

    protected void ShowKeys(KeyAction? waiting = null)
    {
        _waiting = waiting;
        var groups = Style.Row(6, [.. Enum.GetValues<KeyGroup>().Select(group => Wide(Choice($"keys.group.{group}", () => TakeGroup(group), 16, group == _keyGroup)))]);
        var rows = Style.Quiet(new GridContainer { Columns = KeyColumns });
        rows.AddThemeConstantOverride("h_separation", 12);
        rows.AddThemeConstantOverride("v_separation", 5);
        foreach (var action in KeyActions.All.Where(action => action.Group == _keyGroup && IsShown(action)))
        {
            var key = action == waiting ? Texts["keys.press"] : Texts.KeyOf(action);
            rows.AddChild(new KeyRow(action, Texts[action.Words], key, action == waiting, KeyRowWidth, () => Go(() => ShowKeys(action))) { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill });
        }
        var back = Choice("keys.all-back", BringBack);
        back.Disabled = Keyboard.Choice.IsDefault;
        var width = (KeyRowWidth * KeyColumns) + 12;
        Page(
            Texts["menu.keys"],
            groups,
            Style.Paragraph(waiting is null ? Texts["keys.help"] : Texts["keys.waiting", Texts[waiting.Words]], width, 15, waiting is null ? Style.SoftInk : Style.TerracottaDark),
            rows,
            Style.Paragraph(Texts["keys.fixed"], width, 14, Style.SoftInk),
            Style.Row(8, Wide(back), Wide(Choice("menu.back", () => Go(ShowOptions)))));
        if (waiting is not null)
        {
            Stay($"keys.{waiting.Name}");
        }
    }

    // Before the buttons and the city, because Enter, Tab and Space must also be possible.
    public override void _Input(InputEvent @event)
    {
        if (_asked is { } asked && Visible && @event is InputEventKey { Pressed: true, Keycode: Key.Escape })
        {
            GetViewport().SetInputAsHandled();
            LeaveKeys(asked);
            return;
        }
        if (_waiting is not { } action || !Visible || @event is not InputEventKey key)
        {
            return;
        }
        GetViewport().SetInputAsHandled();
        if (!key.Pressed || key.Echo || key.Keycode is Key.Shift or Key.Ctrl or Key.Alt or Key.Meta)
        {
            return;
        }
        if (key.Keycode == Key.Escape)
        {
            LeaveKeys(action);
            return;
        }
        var name = Keyboard.NameOf(key);
        if (!KeyNames.IsFree(name))
        {
            Say(IsFixed(name) ? Texts["keys.not-free", Texts.NameOf(name)] : Texts["keys.not-known"]);
            return;
        }
        if (Keyboard.Choice.Swap(action, name) is var swap && swap.Go.Any(IsShown))
        {
            Go(() => AskSwap(action, name, swap));
            return;
        }
        TakeKey(action, name);
    }

    // An action of another people still swaps its key, but this player cannot see it.
    private static bool IsShown(KeyAction action) => KeyActions.IsFor(action, Texts.People);

    private static bool IsFixed(string name) => name is "Left" or "Right" or "Up" or "Down" || name.StartsWith("Key", StringComparison.Ordinal);

    private void AskSwap(KeyAction action, string name, KeySwap swap)
    {
        _asked = action;
        string Names(IEnumerable<KeyAction> actions) => string.Join(", ", actions.Where(IsShown).Select(item => Texts[item.Words]));
        Label Line(string text, Color? color = null) => Style.Paragraph(text, ChoiceWidth, 16, color);
        var (key, old) = (Texts.NameOf(name), Texts.KeyOf(action));
        Page(
            Texts["keys.taken", key],
            Line(Texts["keys.taken.now", key, Names(swap.Go)]),
            Line(Texts["keys.taken.then"], Style.SoftInk),
            Line(Texts["keys.taken.line", key, Names(swap.Come)], Style.TerracottaDark),
            Line(Texts["keys.taken.line", old, Names(swap.Go)], Style.TerracottaDark),
            Choice("keys.swap", () => TakeKey(action, name), 22, true),
            Choice("keys.keep", () => LeaveKeys(action)));
    }

    private void TakeKey(KeyAction action, string name)
    {
        Keyboard.Change(Keyboard.Choice.With(action, name));
        LeaveKeys(action);
    }

    // The keyboard stays at the action.
    private void LeaveKeys(KeyAction action)
    {
        Go(() => ShowKeys());
        Stay($"keys.{action.Name}");
    }

    private void TakeGroup(KeyGroup group)
    {
        _keyGroup = group;
        Go(() => ShowKeys());
        Stay($"keys.group.{group}");
    }

    private void BringBack()
    {
        Keyboard.Change(KeyChoice.Default);
        Go(() => ShowKeys());
        Say(Texts["keys.are-back"]);
    }
}
