using Godot;

namespace Terra.Game.Audio;

/// <summary>
/// Plays the sounds. Any code can call it: `Sounds.Play(Sound.HornWarning)` for the whole screen, or
/// `Sounds.PlayAt(Sound.Axe, place)` for a place in the world. It stays silent during a capture.
/// </summary>
public sealed partial class Sounds : Node
{
    // More voices of the world at the same time are only noise, and they cost time.
    private const int MostPlaces = 32;
    private const string Voices = "voices";
    private static Sounds? _current;
    private readonly Dictionary<Sound, AudioStream[]> _loaded = [];
    private readonly Dictionary<Sound, int> _last = [];
    private int _places;

    /// <summary>It is false after <see cref="StopAll"/>, when the game closes.</summary>
    public static bool IsOn => _current is not null;

    public override void _EnterTree() => _current = this;

    public override void _ExitTree() => _current = null;

    /// <summary>A sound for the player, such as a horn. It always plays, also during a pause.</summary>
    public static void Play(Sound sound)
    {
        if (_current is not { } sounds)
        {
            return;
        }
        var player = new AudioStreamPlayer
        {
            Stream = sounds.Pick(sound),
            Bus = sound.Bus,
            Autoplay = true,
            ProcessMode = ProcessModeEnum.Always,
        };
        player.Finished += player.QueueFree;
        AddVoice(player);
        sounds.AddChild(player);
    }

    /// <summary>A sound at a place. It does nothing when the camera is too far to hear it.</summary>
    public static void PlayAt(Sound sound, Vector3 place)
    {
        if (_current is not { } sounds || sounds._places >= MostPlaces || sounds.IsTooFar(sound, place))
        {
            return;
        }
        var player = sounds.Voice(sound);
        player.Position = place;
        // No two blows of an axe are equal.
        player.PitchScale = (float)GD.RandRange(0.95, 1.05);
        sounds._places++;
        player.Finished += () =>
        {
            sounds._places--;
            player.QueueFree();
        };
        sounds.AddChild(player);
    }

    /// <summary>
    /// Lets a thing sound until it leaves the world, such as a river. The sound moves with it. The result can change the
    /// loudness later. It is null when the game is silent.
    /// </summary>
    public static AudioStreamPlayer3D? Attach(Sound sound, Node3D thing)
    {
        if (_current is not { } sounds)
        {
            return null;
        }
        var voice = sounds.Voice(sound);
        thing.AddChild(voice);
        return voice;
    }

    /// <summary>Counts a player as a voice, so that <see cref="StopAll"/> finds it.</summary>
    public static void AddVoice(Node player) => player.AddToGroup(Voices);

    /// <summary>Ends all sounds and the music, and plays no new one. It is false when the game was silent.</summary>
    public static bool StopAll(SceneTree tree)
    {
        var wasOn = IsOn;
        _current = null;
        tree.CallGroup(Voices, AudioStreamPlayer.MethodName.Stop);
        return wasOn;
    }

    private bool IsTooFar(Sound sound, Vector3 place) =>
        GetViewport().GetCamera3D() is { } camera && camera.GlobalPosition.DistanceSquaredTo(place) > sound.Reach * sound.Reach;

    private AudioStreamPlayer3D Voice(Sound sound)
    {
        var player = new AudioStreamPlayer3D
        {
            Stream = Pick(sound),
            Bus = sound.Bus,
            Autoplay = true,
            UnitSize = sound.Reach / 8,
            MaxDistance = sound.Reach,
        };
        AddVoice(player);
        return player;
    }

    /// <summary>A variation that is not the one before.</summary>
    private AudioStream Pick(Sound sound)
    {
        if (!_loaded.TryGetValue(sound, out var streams))
        {
            _loaded[sound] = streams = Load(sound);
        }
        var index = streams.Length == 1 ? 0 : GD.RandRange(0, streams.Length - 2);
        if (streams.Length > 1 && _last.TryGetValue(sound, out var last) && index >= last)
        {
            index++;
        }
        _last[sound] = index;
        return streams[index];
    }

    private static AudioStream[] Load(Sound sound)
    {
        var name = $"res://Audio/Sounds/{sound.Name}";
        if (ResourceLoader.Exists($"{name}.ogg"))
        {
            var only = GD.Load<AudioStreamOggVorbis>($"{name}.ogg");
            only.Loop = sound.Loop;
            return [only];
        }
        var found = new List<AudioStream>();
        while (ResourceLoader.Exists($"{name}-{found.Count + 1}.ogg"))
        {
            found.Add(GD.Load<AudioStream>($"{name}-{found.Count + 1}.ogg"));
        }
        return found.Count > 0 ? [.. found] : throw new InvalidOperationException($"No file for the sound {sound.Name}.");
    }
}
