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
    private string? _loading;
    private Tween? _fade;
    private static MusicPlayer? _current;

    public override void _Ready()
    {
        // The music goes on when the player pauses the game.
        ProcessMode = ProcessModeEnum.Always;
        _current = this;
        Sounds.AddVoice(_player);
        AddChild(_player);
        AddChild(_pause);
        _player.Finished += RestAfterPiece;
        _pause.Timeout += StartNext;
    }

    /// <summary>The player wants to hear how loud the music is. So a silence between two pieces ends now.</summary>
    public static void Sample()
    {
        if (_current is { } music && !music._player.Playing && music._pieces.Count > 0)
        {
            music._pause.Stop();
            music.StartNext();
        }
    }

    public override void _ExitTree()
    {
        _current = _current == this ? null : _current;
        TakeLoaded();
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
            RestFor(1);
            return;
        }
        _fade = CreateTween();
        _fade.TweenProperty(_player, "volume_db", Silent, FadeSeconds).SetEase(Tween.EaseType.In).SetTrans(Tween.TransitionType.Quad);
        _fade.TweenCallback(Callable.From(() =>
        {
            _player.Stop();
            RestFor(2);
        }));
    }

    private void RestAfterPiece() => RestFor(GD.RandRange(ShortestPause, LongestPause));

    /// <summary>Silence. The next piece loads now, on another thread, so its start never stops a frame.</summary>
    private void RestFor(double seconds)
    {
        if (_loading != _pieces[_next])
        {
            TakeLoaded();
            _loading = _pieces[_next];
            _ = ResourceLoader.LoadThreadedRequest(_loading);
        }
        _pause.Start(seconds);
    }

    // Godot keeps a piece that it loaded until somebody takes it. Without this, it stays in the memory for ever.
    private AudioStream? TakeLoaded()
    {
        var piece = _loading;
        _loading = null;
        return piece is null ? null : ResourceLoader.LoadThreadedGet(piece) as AudioStream;
    }

    private void StartNext()
    {
        // The pause can end while the game closes.
        if (!Sounds.IsOn)
        {
            return;
        }
        var piece = _pieces[_next];
        _next = (_next + 1) % _pieces.Count;
        if (TakeLoaded() is not { } stream)
        {
            GD.PushWarning($"The music {piece} does not load. Run `bun run play`, which imports it.");
            RestAfterPiece();
            return;
        }
        _player.Stream = stream;
        _player.VolumeDb = 0;
        _player.Play();
    }
}
