using Godot;

namespace Terra.Game.Audio;

/// <summary>
/// All that the player hears: the music of a civilization, and the sounds of the world. Add it before the
/// world, so that a river can call `Sounds.Attach` when it appears. `say` shows a short text on the screen.
/// </summary>
public sealed partial class GameAudio(string civilization, Action<string> say) : Node
{
    public GameAudio()
        : this("roman", _ => { })
    {
    }

    public override void _Ready()
    {
        AudioBuses.Prepare();
        AddChild(new SoundSwitch(say));
        AddChild(new Sounds());
        var music = new MusicPlayer();
        AddChild(music);
        music.Play(civilization);
    }
}
