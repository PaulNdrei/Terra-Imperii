using Godot;

namespace Terra.Game.Moments;

/// <summary>One ring of light on the ground. It grows, fades and goes away.</summary>
internal sealed partial class PulseRing(Color color, float reach, float seconds) : MeshInstance3D
{
    private readonly ShaderMaterial _paint = new() { Shader = GD.Load<Shader>("res://Moments/pulse.gdshader") };
    private double _passed;

    public PulseRing()
        : this(Colors.White, 1, 1)
    {
    }

    public override void _Ready()
    {
        // A box over the ground. The shader finds the ground behind it in the depth of the picture.
        Mesh = new BoxMesh { Size = new Vector3(reach * 2, reach, reach * 2) };
        MaterialOverride = _paint;
        CastShadow = ShadowCastingSetting.Off;
        _paint.SetShaderParameter("color", color);
        _paint.SetShaderParameter("reach", reach);
        _paint.SetShaderParameter("part", 0);
    }

    public override void _Process(double delta)
    {
        _passed += delta;
        var part = (float)(_passed / seconds);
        _paint.SetShaderParameter("part", part);
        if (part >= 1)
        {
            QueueFree();
        }
    }
}
