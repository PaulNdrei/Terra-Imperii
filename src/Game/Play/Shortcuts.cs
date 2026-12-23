using Godot;
using Terra.Play.Build;
using Terra.Play.Selections;
using Terra.Sim.Buildings;

namespace Terra.Game.Play;

/// <summary>
/// The keys of the play. While the menu is open, the letters choose a building. Else W, A, S, D, Q and E move the
/// camera, and the other letters are the buttons of the selection.
/// </summary>
internal sealed partial class Shortcuts(PlayState play, Placer placer, Controls controls) : Node
{
    private const ulong DoubleTap = 400;
    private int _lastGroup;
    private ulong _lastGroupAt;

    public override void _UnhandledKeyInput(InputEvent @event)
    {
        if (@event is InputEventKey { Pressed: true, Echo: false } key && Use(key))
        {
            GetViewport().SetInputAsHandled();
        }
    }

    private bool Use(InputEventKey key)
    {
        // The place of a key counts, not its letter. So the grid is a grid on each keyboard.
        var place = key.PhysicalKeycode == Key.None ? key.Keycode : key.PhysicalKeycode;
        if (place is >= Key.Key1 and <= Key.Key9)
        {
            Group((int)(place - Key.Key0), key.CtrlPressed || key.MetaPressed, key.ShiftPressed);
            return true;
        }
        if (key.CtrlPressed || key.AltPressed || key.MetaPressed)
        {
            return false;
        }
        switch (place)
        {
            case Key.Escape:
                Back();
                return true;
            case Key.Tab when play.Mode is Mode.Menu or Mode.Replacing:
                play.Turn(play.Page + 1);
                return true;
            case Key.Tab:
                play.Selection.NextType(play.World, key.ShiftPressed);
                return true;
            case Key.Space:
                play.TogglePause();
                return true;
            case Key.B:
                play.ToggleMenu();
                play.Use('B');
                return true;
            case Key.N:
                play.ToggleRelation();
                return true;
            case Key.H:
                play.GoHome();
                return true;
            case Key.KpAdd:
                play.ChangeSpeed(1);
                return true;
            case Key.KpSubtract:
                play.ChangeSpeed(-1);
                return true;
        }

        // These signs have another place on each keyboard, so here the letter counts.
        switch (key.Keycode)
        {
            case Key.Period:
                play.NextIdle();
                return true;
            case Key.Plus or Key.Equal:
                play.ChangeSpeed(1);
                return true;
            case Key.Minus:
                play.ChangeSpeed(-1);
                return true;
        }
        return place is >= Key.A and <= Key.Z && Letter((char)('A' + (place - Key.A)));
    }

    private bool Letter(char letter)
    {
        switch (play.Mode)
        {
            case Mode.Menu or Mode.Replacing:
                if (BuildMenu.Pages[play.Page].Of(letter) is { } type)
                {
                    play.Use(letter);
                    play.Choose(type);
                }
                return true;
            case Mode.Placing when letter == 'R':
                placer.Rotate(1);
                return true;
            case Mode.Placing when letter == 'F' && play.Type == BuildingType.Quarry:
                play.GoToStone();
                return true;
        }
        foreach (var command in Commands.Shared(play.World, play.Selection.Active(play.World)))
        {
            if (Commands.Key(command) == letter)
            {
                play.Use(letter);
                play.Do(command);
                return true;
            }
        }
        return false;
    }

    // Esc goes one step back each time: the drag, then the mode, the selection, and then the menu opens.
    private void Back()
    {
        if (controls.Cancel())
        {
            return;
        }
        if (play.IsRelationOpen)
        {
            play.IsRelationOpen = false;
            return;
        }
        if (play.Mode != Mode.Normal)
        {
            play.SetMode(Mode.Normal);
            return;
        }
        if (play.Selection.Focus is not null)
        {
            play.Selection.Set([.. play.Selection.Items]);
            return;
        }
        if (play.Selection.Items.Count == 0)
        {
            play.AskMenu();
            return;
        }
        play.Selection.Click(0, false);
    }

    private void Group(int number, bool saves, bool adds)
    {
        if (saves)
        {
            if (play.Selection.SaveGroup(play.World, number))
            {
                play.Say(play.Texts["group", number]);
            }
            return;
        }
        var before = play.Selection.Items.ToArray();
        if (!play.Selection.LoadGroup(play.World, number))
        {
            return;
        }
        if (adds)
        {
            play.Selection.Set(before.Union(play.Selection.Items));
        }

        // The same number two times goes there.
        var now = Time.GetTicksMsec();
        if (_lastGroup == number && now - _lastGroupAt < DoubleTap)
        {
            play.GoTo(play.Selection.Items);
        }
        (_lastGroup, _lastGroupAt) = (number, now);
    }
}
