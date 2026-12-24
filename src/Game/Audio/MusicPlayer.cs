using Godot;
using Terra.Game.Shell;
using Terra.Play.Hearing;

namespace Terra.Game.Audio;

/// <summary>
/// Plays the pieces of one civilization in a changing order, with silence between them. It lives outside of the scene, so
/// the music goes on when another city comes.
/// </summary>
public sealed partial class MusicPlayer : Node
{
    private const float FadeSeconds = 4f;
    private const float Silent = -60f;

    // Enough for a slow disk. The choice comes so late because it follows the hour of the day.
    private const double SecondsToLoad = 4;

    private static MusicPlayer? _current;

    private readonly AudioStreamPlayer _player = new() { Bus = AudioBuses.Music };
    private readonly Godot.Timer _pause = new() { OneShot = true };
    private readonly MusicDip _dip = new();
    private readonly MusicRests _rests = new(Random.Shared.NextDouble);

    // Each people remembers its last pieces, also while another one plays.
    private readonly Dictionary<string, MusicOrder> _orders = [];
    private string _civilization = "";
    private bool _isOpening;
    private string? _loading;
    private Tween? _fade;

    // The scene of the city gives them. They must not keep an old city in the memory.
    private Func<double>? _hour;
    private bool _isMenu;

    /// <summary>The file of the piece that plays now, or null in a silence. For a test.</summary>
    public static string? Piece => _current is { _player: { Playing: true } player } ? player.Stream.ResourcePath : null;

    /// <summary>How many times the music of a people began anew, and did not only go on. For a test.</summary>
    public static int Openings { get; private set; }

    /// <summary>
    /// The scene of a city begins. The same people keeps its piece or its silence. For another one, the current piece fades
    /// away first.
    /// </summary>
    /// <param name="tree">The game.</param>
    /// <param name="civilization">The name in the music library.</param>
    /// <param name="isMenu">The start menu, which the theme opens.</param>
    /// <param name="hour">The hour of the day in this city.</param>
    public static void Enter(SceneTree tree, string civilization, bool isMenu, Func<double> hour)
    {
        if (_current is null)
        {
            _current = new MusicPlayer();

            // The root is busy while its first scene appears.
            tree.Root.CallDeferred(Node.MethodName.AddChild, _current);
        }
        (_current._hour, _current._isMenu) = (hour, isMenu);
        Callable.From(() => _current?.Change(civilization)).CallDeferred();
    }

    /// <summary>The scene of the city goes away, and its horns with it.</summary>
    public static void Leave()
    {
        if (_current is { } music)
        {
            music._hour = null;
            music._dip.EndCalls();
        }
    }

    /// <summary>A call for the player sounds, such as a horn. The music goes down by some decibels until its end.</summary>
    public static void GiveWay(double seconds, float depth) => _current?._dip.Call(seconds, depth);

    /// <summary>The player wants to hear how loud the music is. So a silence between two pieces ends now.</summary>
    public static void Sample()
    {
        if (_current is { _civilization.Length: > 0 } music && !music._player.Playing)
        {
            music._pause.Stop();
            music.Choose();
            music.Begin();
        }
    }

    public override void _Ready()
    {
        // The music goes on when the player pauses the game.
        ProcessMode = ProcessModeEnum.Always;
        Sounds.AddVoice(_player);
        AddChild(_player);
        AddChild(_pause);
        _player.Finished += () => RestFor(_rests.AfterPiece());
        _pause.Timeout += EndRest;
    }

    public override void _Process(double delta) => AudioBuses.LowerMusic(_dip.Update(delta));

    public override void _ExitTree()
    {
        _current = null;
        TakeLoaded();
    }

    private void Change(string civilization)
    {
        if (civilization == _civilization)
        {
            return;
        }
        _civilization = civilization;
        _isOpening = true;
        Openings++;
        TakeLoaded();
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

    /// <summary>Silence. The next piece loads near its end, on another thread, so its start never stops a frame.</summary>
    private void RestFor(double seconds)
    {
        if (seconds > SecondsToLoad)
        {
            _pause.Start(seconds - SecondsToLoad);
            return;
        }
        Choose();
        _pause.Start(seconds);
    }

    private void EndRest()
    {
        if (_loading is null)
        {
            RestFor(SecondsToLoad);
        }
        else if (_dip.IsUnderCall)
        {
            // Two melodies at once are only noise, and nobody would hear the start of the piece.
            _pause.Start(1);
        }
        else
        {
            Begin();
        }
    }

    private void Choose()
    {
        if (_loading is not null)
        {
            return;
        }
        if (!_orders.TryGetValue(_civilization, out var order))
        {
            _orders[_civilization] = order = new(MusicLibrary.PiecesOf(_civilization), Random.Shared.NextDouble);
        }
        var hour = _hour?.Invoke() ?? 0;
        _loading = MusicLibrary.FileOf(_civilization, _isOpening ? order.Open(hour, _isMenu) : order.Next(hour));
        _isOpening = false;
        _ = ResourceLoader.LoadThreadedRequest(_loading);
    }

    // Godot keeps a piece that it loaded until somebody takes it. Without this, it stays in the memory for ever.
    private AudioStream? TakeLoaded()
    {
        var piece = _loading;
        _loading = null;
        return piece is null ? null : ResourceLoader.LoadThreadedGet(piece) as AudioStream;
    }

    private void Begin()
    {
        // The pause can end while the game closes.
        if (Closing.HasBegun)
        {
            return;
        }
        var piece = _loading;
        if (TakeLoaded() is not { } stream)
        {
            GD.PushWarning($"The music {piece} does not load. Run `bun run play`, which imports it.");
            RestFor(_rests.AfterPiece());
            return;
        }
        _player.Stream = stream;
        _player.VolumeDb = 0;
        _player.Play();
    }
}
