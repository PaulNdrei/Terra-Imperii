using Godot;
using Terra.Game.Shell;

namespace Terra.Game.Audio;

/// <summary>
/// The mute keys: M for the music, Shift+M for all sound. The choice stays for the next start. The game
/// is also silent while its window has no focus. `say` gets the key of a text, not the words.
/// </summary>
public sealed partial class SoundSwitch(Action<string> say) : Node
{
    private const string Section = "audio";
    private static SoundSwitch? _current;

    // A video always has its sound: the person can work in another window meanwhile.
    private readonly bool _isMovie = Engine.GetWriteMoviePath().Length > 0;
    private bool _musicOff;
    private bool _allOff;
    private bool _away;

    public SoundSwitch()
        : this(_ => { })
    {
    }

    public static bool IsMusicOff => _current?._musicOff ?? false;

    public static bool IsAllOff => _current?._allOff ?? false;

    /// <summary>The same as the key M, for a menu.</summary>
    public static void TurnMusic() => _current?.Turn(false);

    /// <summary>The same as Shift+M.</summary>
    public static void TurnAll() => _current?.Turn(true);

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        _current = this;
        (_musicOff, _allOff) = (Settings.Is(Section, "music_off"), Settings.Is(Section, "all_off"));
        Apply();
        say(_allOff ? "sound.start-all-off" : _musicOff ? "sound.start-music-off" : "sound.start");
    }

    public override void _UnhandledKeyInput(InputEvent @event)
    {
        if (@event is not InputEventKey { Pressed: true, Echo: false, Keycode: Key.M, CtrlPressed: false, AltPressed: false } key)
        {
            return;
        }
        Turn(key.ShiftPressed);
        GetViewport().SetInputAsHandled();
    }

    public override void _ExitTree() => _current = _current == this ? null : _current;

    private void Turn(bool isAll)
    {
        if (isAll)
        {
            _allOff = !_allOff;
            say(_allOff ? "sound.all-off" : "sound.all-on");
        }
        else
        {
            _musicOff = !_musicOff;
            say(_allOff ? "sound.start-all-off" : _musicOff ? "sound.music-off" : "sound.music-on");
        }
        Apply();
        Settings.Set(Section, isAll ? "all_off" : "music_off", isAll ? _allOff : _musicOff);
    }

    public override void _Notification(int what)
    {
        if (what is (int)NotificationApplicationFocusOut or (int)NotificationApplicationFocusIn)
        {
            _away = what == NotificationApplicationFocusOut;
            Apply();
        }
    }

    private void Apply()
    {
        AudioServer.SetBusMute(AudioServer.GetBusIndex(AudioBuses.Music), _musicOff && !_isMovie);
        AudioServer.SetBusMute(AudioServer.GetBusIndex("Master"), (_allOff || _away) && !_isMovie);
    }
}
