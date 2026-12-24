using Godot;
using Terra.Game.Shell;

namespace Terra.Game.Audio;

/// <summary>
/// All that the player hears: the music of a civilization, and the sounds of the world. It lives outside of the scene, so the
/// music goes on from one city to the next one.
/// </summary>
internal sealed partial class GameAudio : Node
{
    private static MusicPlayer? _music;

    /// <summary>The city of this civilization is on the screen now. Its music comes softly.</summary>
    public static void Follow(string civilization) => _music?.Play(civilization);

    public override void _Ready()
    {
        AudioBuses.Prepare();
        AddChild(new SoundSwitch(key => Hud.Tell(Language.Texts[key])));
        AddChild(new Sounds());
        AddChild(_music = new MusicPlayer());
    }
}
