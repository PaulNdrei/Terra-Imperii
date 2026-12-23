using Godot;

namespace Terra.Game.World;

/// <summary>The sun, the sky and the color of the air.</summary>
public sealed partial class DayLight : Node3D
{
    private readonly DirectionalLight3D _sun = new()
    {
        RotationDegrees = new Vector3(-29, -28, 0),
        LightColor = new Color(1f, 0.81f, 0.56f),
        LightEnergy = 2.05f,
        LightAngularDistance = 0.5f,
        ShadowEnabled = true,
        ShadowBlur = 1.3f,
        ShadowNormalBias = 1.5f,
        ShadowOpacity = 0.94f,
        DirectionalShadowMode = DirectionalLight3D.ShadowMode.Parallel4Splits,
        DirectionalShadowBlendSplits = false,
        DirectionalShadowFadeStart = 0.85f,
    };

    private Godot.Environment _air = new();

    public override void _Ready()
    {
        AddChild(_sun);
        using var noise = new FastNoiseLite { Seed = 5, Frequency = 0.016f, FractalOctaves = 4 };
        var clouds = noise.GetSeamlessImage(256, 256);
        clouds.Convert(Image.Format.Rgba8);
        clouds.GenerateMipmaps();
        var paint = new ShaderMaterial { Shader = GD.Load<Shader>("res://World/sky.gdshader") };
        paint.SetShaderParameter("clouds", ImageTexture.CreateFromImage(clouds));
        _air = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Sky,
            Sky = new Sky { SkyMaterial = paint, RadianceSize = Sky.RadianceSizeEnum.Size128 },
            AmbientLightSource = Godot.Environment.AmbientSource.Color,
            AmbientLightColor = new Color(0.60f, 0.65f, 0.80f),
            AmbientLightEnergy = 0.68f,
            ReflectedLightSource = Godot.Environment.ReflectionSource.Sky,
            TonemapMode = Godot.Environment.ToneMapper.Filmic,
            TonemapWhite = 2.2f,
            SsaoEnabled = true,
            SsaoRadius = 2.2f,
            SsaoIntensity = 1.6f,
            FogEnabled = true,
            FogMode = Godot.Environment.FogModeEnum.Depth,
            FogDepthBegin = 150,
            FogDepthEnd = 4600,
            FogDepthCurve = 0.75f,
            FogDensity = 1,
            FogLightColor = new Color(0.86f, 0.80f, 0.70f),
            FogAerialPerspective = 0.85f,
            FogSkyAffect = 0,
            AdjustmentEnabled = true,
            AdjustmentSaturation = 1.08f,
            AdjustmentContrast = 1.04f,
        };
        AddChild(new WorldEnvironment { Environment = _air });
    }

    public override void _Process(double delta)
    {
        // From far, the shadows must reach far. From near, they must be sharp.
        var eye = GetViewport().GetCamera3D()?.GlobalPosition.Y ?? 0;
        _sun.DirectionalShadowMaxDistance = Mathf.Clamp(130 + (eye * 2.6f), 150, 1300);

        _sun.DirectionalShadowMode = eye > 220 ? DirectionalLight3D.ShadowMode.Parallel2Splits : DirectionalLight3D.ShadowMode.Parallel4Splits;

        // From far, the player wants to read the map, so the haze begins behind it.
        _air.FogDepthBegin = 220 + (eye * 1.5f);
    }
}
