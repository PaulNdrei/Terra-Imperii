using Godot;
using Terra.Game.Audio;
using Terra.Game.Land;
using Terra.Play.Hearing;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Life;

/// <summary>
/// The sound of the places where people live and work: the mill, the oven, the fires, the families and the market. Each
/// kind has one voice, at the place of that kind that is nearest to the ear. So a large town is not louder than a small one.
/// </summary>
internal sealed partial class TownSounds(SimWorld world, LandView land, Surroundings around) : Node3D
{
    private const float LookSeconds = 0.6f;
    private const float OverGround = 1.2f;

    // Near a street, each sound has its own place. From far, they melt into one.
    private const float NearTown = 45;
    private const float FarTown = 130;

    private static readonly Dictionary<TownSound, Sound> Kinds = new()
    {
        [TownSound.Mill] = Sound.Millstone,
        [TownSound.Oven] = Sound.Oven,
        [TownSound.Hearth] = Sound.Hearth,
        [TownSound.Murmur] = Sound.Murmur,
        [TownSound.Market] = Sound.Market,
        [TownSound.Town] = Sound.Town,
        [TownSound.Grain] = Sound.RipeGrain,
    };

    private readonly Dictionary<TownSound, (RovingVoice Voice, float Strength)> _voices = [];
    private long _tick = -1;
    private bool _stands;
    private float _look;
    private float _baby = 6;

    public TownSounds()
        : this(null!, null!, null!)
    {
    }

    public override void _Ready()
    {
        foreach (var (kind, sound) in Kinds)
        {
            var voice = new RovingVoice(sound, at => land.HeightAt(at.X, at.Y) + OverGround);
            AddChild(voice);
            _voices[kind] = (voice, 0);
        }
    }

    public override void _Process(double delta)
    {
        var step = (float)delta;
        _baby -= step;
        _look -= step;
        if (_look < 0)
        {
            _look = LookSeconds;
            Listen();
        }
        foreach (var (kind, (voice, strength)) in _voices)
        {
            // In a pause nobody moves, so nobody talks and no stone turns. The fires and the wind go on, as the river does.
            var rests = _stands && kind is (TownSound.Mill or TownSound.Murmur or TownSound.Market or TownSound.Town);
            var melts = kind != TownSound.Town ? 1 : Mathf.SmoothStep(NearTown, FarTown, around.Eye.DistanceTo(voice.Position));
            voice.Move(rests ? 0 : strength * melts, step);
        }
    }

    private void Listen()
    {
        (_stands, _tick) = (world.Now == _tick, world.Now);
        var nearest = TownEar.Listen(world)
            .Select(place => (place.Sound, place.Strength, At: new Vector2(place.Place.X / 1000f, place.Place.Z / 1000f)))
            .GroupBy(place => place.Sound)
            .ToDictionary(kind => kind.Key, kind => kind.MinBy(place => place.At.DistanceSquaredTo(Surroundings.Flat(around.Eye))));
        foreach (var kind in Kinds.Keys)
        {
            var voice = _voices[kind].Voice;
            var isThere = nearest.TryGetValue(kind, out var place);
            voice.Goal = isThere ? place.At : null;
            _voices[kind] = (voice, isThere ? place.Strength : 0);
        }
        if (_baby < 0 && !_stands && nearest.TryGetValue(TownSound.Baby, out var home))
        {
            _baby = around.Any(18f, 50f);
            Sounds.PlayAt(Sound.Baby, around.OnGround(home.At) + (Vector3.Up * OverGround));
        }
    }
}
