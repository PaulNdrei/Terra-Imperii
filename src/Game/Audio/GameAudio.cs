using Godot;

namespace Terra.Game.Audio;

/// <summary>All that the player hears: the music of a civilization, and the sounds of the world.</summary>
public sealed partial class GameAudio(string civilization) : Node
{
    public GameAudio()
        : this("roman")
    {
    }

    public override void _Ready()
    {
        AudioBuses.Prepare();
        AddChild(new Sounds());
        var music = new MusicPlayer();
        AddChild(music);
        music.Play(civilization);
    }
}
