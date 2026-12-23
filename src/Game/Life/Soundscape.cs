using Godot;
using Terra.Game.Audio;
using Terra.Game.Land;
using Terra.Game.World;

namespace Terra.Game.Life;

/// <summary>
/// The sound of the land. One voice for each kind of place moves to the nearest place of that kind: the river, the sea
/// and the wood. Birds sing by day, and crickets by night.
/// </summary>
public sealed partial class Soundscape(LandView land, DayLight day) : Node3D
{
    private const float LookSeconds = 0.6f;
    private const float Reach = 110;
    private const float Silent = -60;

    private readonly Surroundings _around = new(land, day, false, null);
    private readonly List<Voice> _voices = [];
    private float _look;
    private float _song = 2;

    public Soundscape()
        : this(null!, new())
    {
    }

    public override void _Ready()
    {
        _around.Look(GetViewport().GetCamera3D());
        Add(Sound.River, _around.IsRiver, () => 1);
        Add(Sound.Sea, at => _around.IsSea(at, 0.3f) && land.DepthAt(at.X, at.Y) < 2.5f, () => 1);
        Add(Sound.WindInTrees, at => land.TreeNear(at, 7), () => 1);
        Add(Sound.Crickets, at => land.DepthAt(at.X, at.Y) < -0.5f, () => day.Night * (1 - day.Winter));
    }

    public override void _Process(double delta)
    {
        var step = (float)delta;
        _look -= step;
        if (_look < 0)
        {
            _look = LookSeconds;
            _around.Look(GetViewport().GetCamera3D());
            foreach (var voice in _voices)
            {
                // The search begins near the middle of the screen, so the first find is almost the nearest.
                var here = voice.Goal is { } goal && goal.DistanceTo(_around.Focus) < 25 ? goal : (Vector2?)null;
                voice.Goal = here ?? _around.Find(_around.Focus, 0, 25, 16, voice.IsGood) ?? _around.Find(_around.Focus, 25, Reach, 40, voice.IsGood);
            }
        }
        foreach (var voice in _voices)
        {
            Move(voice, step);
        }
        Sing(step);
    }

    private void Add(Sound sound, Func<Vector2, bool> isGood, Func<float> strength)
    {
        var place = new Node3D();
        AddChild(place);
        if (Sounds.Attach(sound, place) is { } player)
        {
            player.VolumeDb = Silent;
            _voices.Add(new(place, player, isGood, strength));
        }
    }

    // A voice never jumps: it gets quiet, moves, and comes back.
    private static void Move(Voice voice, float step)
    {
        if (voice.Goal is { } goal && voice.Loud < 0.02f)
        {
            voice.Place.Position = new(goal.X, 1, goal.Y);
        }
        var isThere = voice.Goal is { } end && Surroundings.Flat(voice.Place.Position).DistanceTo(end) < 1;
        voice.Loud = Mathf.MoveToward(voice.Loud, isThere ? voice.Strength() : 0, step * 0.7f);
        voice.Player.VolumeDb = Mathf.Max(Mathf.LinearToDb(voice.Loud), Silent);
    }

    // The blackbird sings most at dawn and in the evening. In winter only few birds sing.
    private void Sing(float step)
    {
        _song -= step;
        if (_song > 0)
        {
            return;
        }
        var hour = day.Now.Hour;
        var isEdge = hour is > 4.6f and < 8 or > 18 and < 20.5f;
        _song = _around.Any(isEdge ? 1.5f : 4, isEdge ? 6 : 15) * (1 + (day.Winter * 2.5f));
        if (day.Night > 0.75f)
        {
            if (_around.Any(3) == 0 && _around.Find(_around.Focus, 10, 70, 20, at => land.TreeNear(at, 6)) is { } owl)
            {
                Sounds.PlayAt(Sound.Owl, _around.OnGround(owl) + new Vector3(0, 6, 0));
            }
            return;
        }
        if (_around.Find(_around.Focus, 5, 70, 20, at => land.TreeNear(at, 6)) is { } tree)
        {
            var any = _around.Any(10);
            var bird = isEdge && any < 6 ? Sound.Blackbird : any < 7 ? Sound.Sparrow : any < 9 ? Sound.Blackbird : Sound.Dove;
            Sounds.PlayAt(bird, _around.OnGround(tree) + new Vector3(0, 6, 0));
        }
    }

    private sealed class Voice(Node3D place, AudioStreamPlayer3D player, Func<Vector2, bool> isGood, Func<float> strength)
    {
        public Node3D Place { get; } = place;
        public AudioStreamPlayer3D Player { get; } = player;
        public Func<Vector2, bool> IsGood { get; } = isGood;
        public Func<float> Strength { get; } = strength;
        public Vector2? Goal { get; set; }
        public float Loud { get; set; }
    }
}
