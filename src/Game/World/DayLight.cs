using Godot;

namespace Terra.Game.World;

/// <summary>The sun, the sky and the color of the air.</summary>
public sealed partial class DayLight : Node3D
{
    public override void _Ready()
    {
        AddChild(new DirectionalLight3D
        {
            RotationDegrees = new Vector3(-38, -52, 0),
            LightColor = new Color(1f, 0.87f, 0.68f),
            LightEnergy = 1.5f,
            ShadowEnabled = true,
            ShadowBlur = 1.4f,
            DirectionalShadowMaxDistance = 220,
        });
        var sky = new ProceduralSkyMaterial
        {
            SkyTopColor = new Color(0.27f, 0.52f, 0.78f),
            SkyHorizonColor = new Color(0.93f, 0.83f, 0.67f),
            GroundHorizonColor = new Color(0.93f, 0.83f, 0.67f),
            GroundBottomColor = new Color(0.45f, 0.42f, 0.33f),
        };
        AddChild(new WorldEnvironment
        {
            Environment = new Godot.Environment
            {
                BackgroundMode = Godot.Environment.BGMode.Sky,
                Sky = new Sky { SkyMaterial = sky },
                AmbientLightSource = Godot.Environment.AmbientSource.Sky,
                AmbientLightEnergy = 0.55f,
                TonemapMode = Godot.Environment.ToneMapper.Filmic,
                TonemapWhite = 1.6f,
                SsaoEnabled = true,
                SsaoRadius = 1.5f,
                FogEnabled = true,
                FogLightColor = new Color(0.90f, 0.80f, 0.66f),
                FogDensity = 0.0006f,
                FogAerialPerspective = 0.4f,
            },
        });
    }
}
