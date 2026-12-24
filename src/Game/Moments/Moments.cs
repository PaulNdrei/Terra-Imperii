using System.Globalization;
using Godot;
using Terra.Game.Audio;
using Terra.Game.Shell;
using Terra.Play.Time;

namespace Terra.Game.Moments;

/// <summary>
/// Makes an important moment felt: the camera shakes, a soft ring of light goes over the ground, and a sound plays. Any
/// code can call it: `Moments.Show(Moment.BuildingReady, place)`. It works together with each camera.
/// `--moment=x,y,z` shows one after a second, for pictures.
/// </summary>
public sealed partial class Moments : Node3D
{
    // The camera moves this many metres at the strongest shake, when it is 100 m away from its place.
    private const float Largest = 1.3f;
    private const float Farthest = 400;
    private static Moments? _current;
    private readonly FastNoiseLite _noise = new() { Frequency = 1, NoiseType = FastNoiseLite.NoiseTypeEnum.SimplexSmooth };
    private float _shake;
    private float _fade = 1;
    private double _time;
    private readonly RingPace _pace = new();
    private double _now;

    /// <summary>The player can turn the shakes off. The interface sets it.</summary>
    public static bool Shakes { get; set; } = true;

    public override void _EnterTree() => _current = this;

    public override void _ExitTree() => _current = null;

    public override void _Ready()
    {
        // The first ring makes the card prepare its material. It has no light, and nobody sees it.
        AddChild(new PulseRing(Colors.Black, 5, 0.3f) { ExtraCullMargin = 10_000 });
        if (Arguments.Value("moment") is { } text)
        {
            var parts = text.Split(',').Select(part => float.Parse(part, CultureInfo.InvariantCulture)).ToArray();
            GetTree().CreateTimer(1).Timeout += () => Show(Moment.BuildingReady, new(parts[0], parts[1], parts[2]));
        }
    }

    /// <summary>Shows a moment at a place in the world.</summary>
    public static void Show(Moment moment, Vector3 place)
    {
        var share = moment.IsOften && _current is { } moments ? moments._pace.Next(moments._now) : 1;
        if (moment.Shake > 0 && share == 1)
        {
            Shake(moment.Shake, moment.Seconds * 0.5f, place);
        }
        if (moment.Reach > 0)
        {
            Pulse(place, moment.Color * share, moment.Reach * share, moment.Seconds);
        }
        if (moment.Sound is { } sound)
        {
            if (moment.IsForAll)
            {
                Sounds.Play(sound);
            }
            else
            {
                Sounds.PlayAt(sound, place);
            }
        }
    }

    /// <summary>Shakes the camera. A strength of 1 is the most. With a place, the shake is weaker from far.</summary>
    public static void Shake(float strength, float seconds, Vector3? place = null)
    {
        if (_current is not { } moments || !Shakes)
        {
            return;
        }
        var far = place is { } at && moments.GetViewport().GetCamera3D() is { } camera ? camera.GlobalPosition.DistanceTo(at) : 0;
        var felt = strength * (1 - Mathf.SmoothStep(60, Farthest, far));
        if (felt > moments._shake)
        {
            (moments._shake, moments._fade) = (felt, felt / Mathf.Max(seconds, 0.05f));
        }
    }

    /// <summary>A soft ring of light that grows over the ground from a place.</summary>
    public static void Pulse(Vector3 place, Color color, float reach, float seconds = 1.6f)
    {
        if (_current is { } moments)
        {
            moments.AddChild(new PulseRing(color, reach, seconds) { Position = place });
        }
    }

    public override void _Process(double delta)
    {
        _now += delta;
        if (GetViewport().GetCamera3D() is not { } camera || (_shake <= 0 && camera.HOffset == 0 && camera.VOffset == 0))
        {
            return;
        }
        _time += delta;
        _shake = Mathf.Max(_shake - (_fade * (float)delta), 0);

        // The offset of the camera, not its place: so the camera code does not need to know the shake.
        var power = _shake * _shake * Largest * Mathf.Clamp(camera.GlobalPosition.Y / 100, 0.06f, 1.5f);
        camera.HOffset = _noise.GetNoise1D((float)_time * 13) * power;
        camera.VOffset = _noise.GetNoise1D(((float)_time * 13) + 500) * power;
    }
}
