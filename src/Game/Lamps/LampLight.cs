using Godot;
using Terra.Game.World;

namespace Terra.Game.Lamps;

/// <summary>
/// Lights the lamps in the evening, one after another, and puts them out in the morning. Far lamps are only small
/// meshes and a picture of their light on the ground. The nearest ones are real lights, for people and buildings.
/// </summary>
public sealed partial class LampLight(DayLight day, float mapSize) : Node3D
{
    private const int RealLights = 8;
    private const float RealReach = 75;
    private const int Values = 20;

    private static readonly StringName LampsOn = "lamps_on";
    private readonly OmniLight3D[] _real = new OmniLight3D[RealLights];
    private readonly LampMap _map = new(mapSize);
    private readonly MultiMeshInstance3D _flames = Many("flame");
    private readonly MultiMeshInstance3D _windows = Many("window");
    private Lamp[] _lamps = [];
    private Task<byte[]>? _painting;
    private bool _changed = true;
    private double _time;

    public LampLight()
        : this(new(), 1)
    {
    }

    /// <summary>The share of the lamps that are on now, from 0 to 1.</summary>
    public float On { get; private set; }

    /// <summary>Replaces all lamps. Call it when a building starts or ends, not in each frame.</summary>
    public void Show(IEnumerable<Lamp> lamps)
    {
        _lamps = [.. lamps];
        Fill(_windows, [.. _lamps.Where(lamp => lamp.Kind == LampKind.Window)]);
        Fill(_flames, _lamps);
        _changed = true;
    }

    public override void _Ready()
    {
        AddChild(_flames);
        AddChild(_windows);
        for (var i = 0; i < RealLights; i++)
        {
            _real[i] = new OmniLight3D { Visible = false, OmniAttenuation = 1.3f, LightSpecular = 0.2f };
            AddChild(_real[i]);
        }
        _map.Show(_map.Paint(_lamps));
        _changed = false;
    }

    public override void _Process(double delta)
    {
        _time += delta;
        var hour = day.Now.Hour;
        On = hour < 12 ? 1 - Mathf.SmoothStep(4.8f, 6.3f, hour) : Mathf.SmoothStep(18.9f, 20.9f, hour);
        RenderingServer.GlobalShaderParameterSet(LampsOn, On);
        _flames.Visible = _windows.Visible = On > 0;
        if (_painting is { IsCompleted: true })
        {
            _map.Show(_painting.GetAwaiter().GetResult());
            _painting = null;
        }
        if (_changed && _painting is null)
        {
            var lamps = _lamps;
            _painting = Task.Run(() => _map.Paint(lamps));
            _changed = false;
        }
        PlaceRealLights();
    }

    public override void _ExitTree() => _painting?.Wait();

    // The light of a lamp is weaker near the end of the reach, so a real light never appears suddenly.
    private void PlaceRealLights()
    {
        var eye = GetViewport().GetCamera3D()?.GlobalPosition ?? Vector3.Zero;
        var near = On <= 0
            ? []
            : _lamps
                .Select(lamp => (Lamp: lamp, Far: lamp.Place.Origin.DistanceTo(eye) / Mathf.Sqrt(lamp.Strength)))
                .Where(item => item.Far < RealReach)
                .OrderBy(item => item.Far)
                .Take(RealLights + 1)
                .ToList();
        var end = near.Count > RealLights ? near[RealLights].Far : RealReach;
        for (var i = 0; i < RealLights; i++)
        {
            var light = _real[i];
            light.Visible = i < near.Count;
            if (!light.Visible)
            {
                continue;
            }
            var (lamp, far) = near[i];
            var isWindow = lamp.Kind == LampKind.Window;
            var time = (float)_time + (lamp.Turn * 60);
            var beat = 1 + (lamp.Flicker * 0.25f * Mathf.Sin(time * 11) * Mathf.Sin(time * 6.3f));
            var on = Mathf.SmoothStep(lamp.Turn - 0.08f, lamp.Turn + 0.04f, (On * 1.12f) - 0.08f);
            light.Position = lamp.Place.Origin + (isWindow ? lamp.Place.Basis.Z * -0.9f : new Vector3(0, 0.25f, 0));
            light.LightColor = lamp.Color;
            light.OmniRange = lamp.Reach * 1.1f;
            light.LightEnergy = lamp.Strength * 1.6f * on * beat * Mathf.Clamp((end - far) / (end * 0.2f), 0, 1);
        }
    }

    // The color of a copy is the color of the lamp with its strength. The other data is its turn, its flicker, its kind
    // and its reach.
    private static void Fill(MultiMeshInstance3D node, Lamp[] lamps)
    {
        var values = new float[lamps.Length * Values];
        for (var i = 0; i < lamps.Length; i++)
        {
            var lamp = lamps[i];
            var place = lamp.Place;
            var (x, y, z) = (place.Basis.X * lamp.Size.X, place.Basis.Y * lamp.Size.Y, place.Basis.Z);
            var color = lamp.Color.SrgbToLinear();
            ReadOnlySpan<float> one =
            [
                x.X, y.X, z.X, place.Origin.X,
                x.Y, y.Y, z.Y, place.Origin.Y,
                x.Z, y.Z, z.Z, place.Origin.Z,
                color.R, color.G, color.B, lamp.Strength,
                lamp.Turn, lamp.Flicker, (float)lamp.Kind, lamp.Reach,
            ];
            one.CopyTo(values.AsSpan(i * Values));
        }
        node.Multimesh.InstanceCount = lamps.Length;
        if (lamps.Length > 0)
        {
            node.Multimesh.Buffer = values;
        }
    }

    private static MultiMeshInstance3D Many(string shader) => new()
    {
        Multimesh = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            UseColors = true,
            UseCustomData = true,
            Mesh = new QuadMesh { Size = Vector2.One },
        },
        MaterialOverride = new ShaderMaterial { Shader = GD.Load<Shader>($"res://Lamps/{shader}.gdshader") },
        CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        CustomAabb = new Aabb(Vector3.One * -5000, Vector3.One * 10000),
    };
}
