using Godot;
using Terra.Game.Buildings;
using Terra.Game.World;

namespace Terra.Game.Lamps;

/// <summary>
/// The light of the fires and the small lamps in the open rooms near the camera. These are the only real lights at night.
/// They have no shadow, and they touch only open buildings and people, so no light goes through a wall to the street.
/// </summary>
internal sealed partial class RoomLights(CityView city, LampLight lamps, DayLight day) : Node3D
{
    /// <summary>The layer of the things that these lights touch.</summary>
    public const uint Layer = 1 << 1;

    private const int Most = 6;
    private const float FireReach = 5.2f;
    private const float LampReach = 3.6f;
    private const float FireEnergy = 1.9f;
    private const float LampEnergy = 0.75f;

    // By day the sun is stronger, but a fire still warms the wall behind it.
    private const float ByDay = 0.3f;
    private const float FadeSeconds = 0.6f;

    private static readonly Color OfFire = new("ff9440");
    private static readonly Color OfLamp = new("ffb060");

    private readonly OmniLight3D[] _lights = new OmniLight3D[Most];
    private readonly (int Building, string Marker)[] _places = new (int, string)[Most];
    private readonly float[] _strength = new float[Most];
    private double _time;

    public RoomLights()
        : this(null!, null!, null!)
    {
    }

    public override void _Ready()
    {
        for (var i = 0; i < Most; i++)
        {
            _lights[i] = new OmniLight3D { LightCullMask = Layer, ShadowEnabled = false, LightSpecular = 0, OmniAttenuation = 1.1f, Visible = false };
            AddChild(_lights[i]);
        }
    }

    public override void _Process(double delta)
    {
        _time += delta;
        if (GetViewport().GetCamera3D()?.GlobalPosition is not { } eye)
        {
            return;
        }
        var wanted = Wanted(eye);
        for (var i = 0; i < Most; i++)
        {
            Follow(i, wanted, (float)delta);
        }
    }

    // The nearest fires and lamps of the rooms that somebody can look into.
    private Dictionary<(int Building, string Marker), Glow> Wanted(Vector3 eye)
    {
        List<(float Far, (int, string) Key, Glow Glow)> all = [];
        foreach (var (id, view) in city.Views)
        {
            if (!view.IsOpen || !view.IsReady)
            {
                continue;
            }
            var lampOn = lamps.On * lamps.StrengthOf(id);
            foreach (var (name, marker) in view.Model.Places.All)
            {
                var isFire = name.StartsWith("Fire", StringComparison.Ordinal);
                if (isFire ? !view.IsLit : lampOn <= 0 || !name.StartsWith("RoomLamp", StringComparison.Ordinal))
                {
                    continue;
                }
                var place = view.Transform * (marker.Origin + (Vector3.Up * (isFire ? 0.35f : 0.12f)));
                all.Add((eye.DistanceSquaredTo(place), (id, name), new(place, isFire, isFire ? 1 : lampOn)));
            }
        }
        return all.OrderBy(item => item.Far).Take(Most).ToDictionary(item => item.Key, item => item.Glow);
    }

    // A light keeps its fire as long as it can, and goes to another one only when it is dark. So no light jumps.
    private void Follow(int i, Dictionary<(int Building, string Marker), Glow> wanted, float seconds)
    {
        var light = _lights[i];
        if (_strength[i] <= 0 && !wanted.ContainsKey(_places[i]))
        {
            _places[i] = wanted.Keys.FirstOrDefault(key => !_places.Contains(key));
        }
        var isWanted = wanted.TryGetValue(_places[i], out var glow);
        _strength[i] = Mathf.MoveToward(_strength[i], isWanted ? glow.Strength : 0, seconds / FadeSeconds);
        light.Visible = _strength[i] > 0;
        if (!light.Visible)
        {
            return;
        }
        if (isWanted)
        {
            light.Position = glow.Place;
            (light.OmniRange, light.LightColor) = glow.IsFire ? (FireReach, OfFire) : (LampReach, OfLamp);
        }
        // A slow, small movement. A fast one makes the eye tired.
        var isFire = light.OmniRange == FireReach;
        var time = (float)_time + (i * 7.3f);
        var beat = 1 + ((isFire ? 0.07f : 0.03f) * (Mathf.Sin(time * 3.1f) + (0.6f * Mathf.Sin((time * 7.7f) + 1.3f))));
        light.LightEnergy = (isFire ? FireEnergy * Mathf.Lerp(ByDay, 1, day.Night) : LampEnergy) * _strength[i] * beat;
    }

    private readonly record struct Glow(Vector3 Place, bool IsFire, float Strength);
}
