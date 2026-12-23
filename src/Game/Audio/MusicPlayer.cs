using Godot;

namespace Terra.Game.Audio;

/// <summary>Plays the pieces of one civilization in a circle, with silence between them.</summary>
public sealed partial class MusicPlayer : Node
{
    private const float FadeSeconds = 4f;
    private const float ShortestPause = 6f;
    private const float LongestPause = 16f;
    private const float Silent = -60f;
    private readonly AudioStreamPlayer _player = new() { Bus = AudioBuses.Music };
    private readonly Godot.Timer _pause = new() { OneShot = true };
    private IReadOnlyList<string> _pieces = [];
    private string _civilization = "";
    private int _next;
    private Tween? _fade;

    public override void _Ready()
    {
        // The music goes on when the player pauses the game.
        ProcessMode = ProcessModeEnum.Always;
        AddChild(_player);
        AddChild(_pause);
        _player.Finished += () => _pause.Start(GD.RandRange(ShortestPause, LongestPause));
        _pause.Timeout += StartNext;
    }

    /// <summary>Changes to the music of a civilization. The current piece fades away first.</summary>
    public void Play(string civilization)
    {
        if (civilization == _civilization)
        {
            return;
        }
        _civilization = civilization;
        _pieces = MusicLibrary.PiecesOf(civilization);
        _next = 0;
        Skip();
    }

    /// <summary>Fades the current piece away and starts the next one after a short silence.</summary>
    public void Skip()
    {
        _fade?.Kill();
        _pause.Stop();
        if (!_player.Playing)
        {
            _pause.Start(1);
            return;
        }
        _fade = CreateTween();
        _fade.TweenProperty(_player, "volume_db", Silent, FadeSeconds).SetEase(Tween.EaseType.In).SetTrans(Tween.TransitionType.Quad);
        _fade.TweenCallback(Callable.From(() =>
        {
            _player.Stop();
            _pause.Start(2);
        }));
    }

    private void StartNext()
    {
        _player.Stream = GD.Load<AudioStream>(_pieces[_next]);
        _player.VolumeDb = 0;
        _player.Play();
        _next = (_next + 1) % _pieces.Count;
    }
}
