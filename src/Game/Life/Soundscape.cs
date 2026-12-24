using Godot;
using Terra.Game.Audio;
using Terra.Game.Land;
using Terra.Game.World;
using Terra.Sim.Sight;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Life;

/// <summary>
/// The sound of the land. One voice for each kind of place moves to the nearest place of that kind: the river, the sea
/// and the wood. Birds sing by day, and crickets by night. In winter the wind goes over the snow. <see cref="TownSounds"/>
/// does the same for the town.
/// </summary>
public sealed partial class Soundscape(SimWorld world, LandView land, DayLight day) : Node3D
{
    private const float LookSeconds = 0.6f;
    private const float Reach = 110;

    private readonly Surroundings _around = new(land, day, false, null);
    private readonly List<(RovingVoice Voice, Func<Vector2, bool> IsGood, Func<float> Strength)> _voices = [];
    private float _look;
    private float _song = 2;

    public Soundscape()
        : this(null!, null!, new())
    {
    }

    public override void _Ready()
    {
        _around.Look(GetViewport().GetCamera3D());
        Add(Sound.River, at => IsKnown(at) && _around.IsRiver(at), () => 1);
        Add(Sound.Sea, at => IsKnown(at) && _around.IsSea(at, 0.3f) && land.DepthAt(at.X, at.Y) < 2.5f, () => 1);
        Add(Sound.WindInTrees, at => IsKnown(at) && land.TreeNear(at, 7), () => 1);
        Add(Sound.Crickets, at => IsKnown(at) && land.DepthAt(at.X, at.Y) < -0.5f, () => day.Night * (1 - day.Winter));
        Add(Sound.WinterWind, at => IsKnown(at) && land.DepthAt(at.X, at.Y) < -0.5f, () => day.Winter);
        AddChild(new TownSounds(world, land, _around));
    }

    public override void _Process(double delta)
    {
        var step = (float)delta;
        _look -= step;
        if (_look < 0)
        {
            _look = LookSeconds;
            _around.Look(GetViewport().GetCamera3D());
            foreach (var (voice, isGood, _) in _voices)
            {
                // The search begins near the middle of the screen, so the first find is almost the nearest.
                var here = voice.Goal is { } goal && goal.DistanceTo(_around.Focus) < 25 ? goal : (Vector2?)null;
                voice.Goal = here ?? _around.Find(_around.Focus, 0, 25, 16, isGood) ?? _around.Find(_around.Focus, 25, Reach, 40, isGood);
            }
        }
        foreach (var (voice, _, strength) in _voices)
        {
            voice.Move(strength(), step);
        }
        Sing(step);
    }

    private void Add(Sound sound, Func<Vector2, bool> isGood, Func<float> strength)
    {
        var voice = new RovingVoice(sound, _ => 1);
        AddChild(voice);
        _voices.Add((voice, isGood, strength));
    }

    // The empty paper of the map tells nothing, so it is silent too.
    private static bool IsKnown(Vector2 at) => SightView.At(at) != View.Unknown;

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
                Surroundings.PlayAt(Sound.Owl, _around.OnGround(owl) + new Vector3(0, 6, 0));
            }
            return;
        }
        if (_around.Find(_around.Focus, 5, 70, 20, at => land.TreeNear(at, 6)) is { } tree)
        {
            var any = _around.Any(10);
            var bird = isEdge && any < 6 ? Sound.Blackbird : any < 7 ? Sound.Sparrow : any < 9 ? Sound.Blackbird : Sound.Dove;
            Surroundings.PlayAt(bird, _around.OnGround(tree) + new Vector3(0, 6, 0));
        }
    }
}
