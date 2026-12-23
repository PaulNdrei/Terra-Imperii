using Godot;

namespace Terra.Game.Audio;

/// <summary>
/// The mute keys: M for the music, Shift+M for all sound. The choice stays for the next start. The game
/// is also silent while its window has no focus.
/// </summary>
public sealed partial class SoundSwitch(Action<string> say) : Node
{
    private const string File = "user://settings.cfg";
    private const string Section = "audio";
    private readonly ConfigFile _settings = new();
    private bool _musicOff;
    private bool _allOff;
    private bool _away;

    public SoundSwitch()
        : this(_ => { })
    {
    }

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        // The first start has no file. The settings are then empty, and all sound is on.
        _settings.Load(File);
        _musicOff = _settings.GetValue(Section, "music_off", false).AsBool();
        _allOff = _settings.GetValue(Section, "all_off", false).AsBool();
        Apply();
        say(_allOff ? "All sound is off. Shift+M: on" : _musicOff ? "The music is off. M: on" : "M: music on or off    Shift+M: all sound");
    }

    public override void _UnhandledKeyInput(InputEvent @event)
    {
        if (@event is not InputEventKey { Pressed: true, Echo: false, Keycode: Key.M, CtrlPressed: false, AltPressed: false } key)
        {
            return;
        }
        if (key.ShiftPressed)
        {
            _allOff = !_allOff;
            say(_allOff ? "All sound: off" : "All sound: on");
        }
        else
        {
            _musicOff = !_musicOff;
            say((_musicOff ? "Music: off" : "Music: on") + (_allOff ? "    (all sound is off, Shift+M)" : ""));
        }
        Apply();
        _settings.SetValue(Section, "music_off", _musicOff);
        _settings.SetValue(Section, "all_off", _allOff);
        if (_settings.Save(File) is var error and not Error.Ok)
        {
            GD.PushWarning($"The sound settings were not saved: {error}");
        }
        GetViewport().SetInputAsHandled();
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
        AudioServer.SetBusMute(AudioServer.GetBusIndex(AudioBuses.Music), _musicOff);
        AudioServer.SetBusMute(AudioServer.GetBusIndex("Master"), _allOff || _away);
    }
}
