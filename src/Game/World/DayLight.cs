using Godot;

namespace Terra.Game.World;

/// <summary>
/// The sun, the moon, the sky and the color of the air. It reads the time in each frame and gives it to every shader,
/// as `global uniform` values. `World/air.gdshaderinc` explains them.
/// </summary>
public sealed partial class DayLight(WorldClock clock) : Node3D
{
    /// <summary>In the first frames, everything that appears later in the game shows once with no size or no light.</summary>
    public const ulong WarmFrames = 8;

    private const float MoonLight = 0.5f;
    private static readonly Color MoonColor = new("9cb6ff");

    // One light is the sun and then the moon. It changes its place when it gives no light, so nobody sees the change.
    private readonly DirectionalLight3D _light = new()
    {
        LightAngularDistance = 0,
        ShadowEnabled = true,
        ShadowBlur = 1.7f,
        ShadowNormalBias = 1.5f,
        ShadowOpacity = 0.94f,
        DirectionalShadowMode = DirectionalLight3D.ShadowMode.Parallel4Splits,
        DirectionalShadowBlendSplits = false,
        DirectionalShadowFadeStart = 0.85f,
    };

    private readonly Godot.Environment _air = new()
    {
        BackgroundMode = Godot.Environment.BGMode.Color,
        AmbientLightSource = Godot.Environment.AmbientSource.Color,
        ReflectedLightSource = Godot.Environment.ReflectionSource.Disabled,
        TonemapMode = Godot.Environment.ToneMapper.Filmic,
        TonemapWhite = 2.2f,
        SsaoEnabled = true,
        SsaoRadius = 2.2f,
        SsaoIntensity = 1.6f,
        FogEnabled = true,
        FogMode = Godot.Environment.FogModeEnum.Depth,
        FogDepthEnd = LastHaze,
        FogDepthCurve = 0.75f,
        FogSkyAffect = 0,
        GlowEnabled = true,
        GlowIntensity = 0.4f,
        GlowBlendMode = Godot.Environment.GlowBlendModeEnum.Additive,
        GlowHdrThreshold = 1.25f,
        GlowHdrScale = 1.2f,
        AdjustmentEnabled = true,
        AdjustmentContrast = 1.04f,
    };

    private const float LastHaze = 4600;
    private readonly ShaderMaterial _sky = new();

    public DayLight()
        : this(new(null))
    {
    }

    /// <summary>The time that the screen shows now.</summary>
    public WorldTime Now { get; private set; } = clock.Now();

    /// <summary>0 by day and 1 at night. It follows the light, not the clock.</summary>
    public float Night { get; private set; }

    /// <summary>0 with no snow, and 1 in the middle of the winter.</summary>
    public float Winter => Seasons.Winter(Now.Year);

    public override void _Ready()
    {
        AddChild(_light);
        AddChild(new WorldEnvironment { Environment = _air });
        using var noise = new FastNoiseLite { Seed = 5, Frequency = 0.016f, FractalOctaves = 4 };
        var clouds = noise.GetSeamlessImage(256, 256);
        clouds.Convert(Image.Format.Rgba8);
        clouds.GenerateMipmaps();
        _sky.Shader = GD.Load<Shader>("res://World/sky.gdshader");
        _sky.SetShaderParameter("clouds", ImageTexture.CreateFromImage(clouds));
        AddChild(new MeshInstance3D
        {
            Mesh = WholeScreen(),
            MaterialOverride = _sky,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            CustomAabb = new Aabb(Vector3.One * -1e5f, Vector3.One * 2e5f),
        });
        Show(Now);
    }

    public override void _Process(double delta)
    {
        clock.Advance(delta);
        Now = clock.Now();
        Show(Now);
    }

    private void Show(WorldTime now)
    {
        var colors = DayColors.At(now.Hour);
        var sun = SkyPath.Sun(now.Hour, Winter);
        var moon = SkyPath.Moon(now.Hour);
        Night = now.Hour < 12 ? 1 - Mathf.SmoothStep(4.2f, 5.6f, now.Hour) : Mathf.SmoothStep(19.7f, 21.0f, now.Hour);
        var moonlight = MoonLight * (now.Hour < 12 ? 1 - Mathf.SmoothStep(3.6f, 4.6f, now.Hour) : Mathf.SmoothStep(20.25f, 21.5f, now.Hour));
        var isSun = moonlight <= 0;
        var from = SkyPath.Lifted(isSun ? sun : moon, isSun ? 10 : 20);
        _light.LookAtFromPosition(from, Vector3.Zero, Vector3.Up);
        _light.LightColor = isSun ? new(colors.Sun, 1) : MoonColor;
        _light.LightEnergy = isSun ? colors.Sun.A * Mathf.SmoothStep(4.6f, 5.4f, now.Hour) * Mathf.Lerp(1, 0.9f, Winter) : moonlight;
        _light.LightSpecular = isSun ? Mathf.Lerp(0.55f, 0.25f, Mathf.SmoothStep(0.08f, 0.35f, sun.Y)) : 1.6f;
        _light.ShadowOpacity = isSun ? 0.94f : 0.8f;
        _air.AmbientLightColor = new(colors.Shade, 1);
        _air.AmbientLightEnergy = colors.Shade.A;
        _air.AdjustmentSaturation = colors.Saturation;
        ShowSky(now, colors, sun, moon);
        FitToCamera(colors);
    }

    private void ShowSky(WorldTime now, DayColors colors, Vector3 sun, Vector3 moon)
    {
        static Vector3 Three(Color color) => new(color.R, color.G, color.B);
        static Vector4 Four(Color color) => new(color.R, color.G, color.B, color.A);
        Give("sky_top", Three(colors.Top));
        Give("sky_middle", Three(colors.Middle));
        Give("sky_low", Three(colors.Low));
        Give("sky_glow", Four(colors.Glow));
        Give("sun_way", sun);
        Give("moon_way", moon);
        Give("night", Night);
        Give("season", now.Year);
        Give("cloud_drift", (float)(now.Elapsed % 1000 * 600));
        _sky.SetShaderParameter("cloud_bright", Three(colors.CloudBright));
        _sky.SetShaderParameter("cloud_dark", Three(colors.CloudDark));
        _sky.SetShaderParameter("halo", Four(colors.Halo));
    }

    private void FitToCamera(DayColors colors)
    {
        // From far, the shadows must reach far. From near, they must be sharp.
        var eye = GetViewport().GetCamera3D()?.GlobalPosition.Y ?? 0;
        _light.DirectionalShadowMaxDistance = Mathf.Clamp(130 + (eye * 2.6f), 150, 1300);

        // The sun draws the city again for each picture of the shadows. From above, all places are at almost the same
        // distance, so one picture is as sharp as four. That takes away a quarter of all triangles of a town.
        _light.DirectionalShadowMode = eye switch
        {
            < 24 => DirectionalLight3D.ShadowMode.Parallel4Splits,
            < 150 => DirectionalLight3D.ShadowMode.Orthogonal,
            _ => DirectionalLight3D.ShadowMode.Parallel2Splits,
        };

        // From far, the player wants to read the map, so the haze begins behind it.
        var begin = Mathf.Lerp(260, 120, colors.Haze) + (eye * 1.5f);
        var strength = Mathf.Lerp(0.8f, 1, colors.Haze);
        Give("haze_reach", new Vector4(begin, LastHaze, strength, colors.Mist * Mathf.Lerp(1, 0.4f, Mathf.Clamp((eye - 150) / 400, 0, 1))));

        // Other materials use the fog of Godot, with one color for all directions.
        _air.FogDepthBegin = begin;
        _air.FogDensity = strength;
        _air.FogLightColor = colors.Low.Lerp(colors.Middle, 0.3f).LinearToSrgb();
    }

    private static void Give(StringName name, Variant value) => RenderingServer.GlobalShaderParameterSet(name, value);

    // One triangle that is larger than the screen.
    private static ArrayMesh WholeScreen()
    {
        var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = new Vector3[] { new(-1, -1, 0), new(3, -1, 0), new(-1, 3, 0) };
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        return mesh;
    }
}
