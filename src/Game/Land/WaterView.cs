using Godot;
using Terra.Game.Shell;
using Terra.Play.Maps;

namespace Terra.Game.Land;

/// <summary>The sea and the river, with the colors of the place and the details that the player chose.</summary>
internal sealed partial class WaterView : Node3D
{
    private readonly ShaderMaterial _material;
    private bool? _isLiving;

    public WaterView(Relief relief, ShaderMaterial material, WaterLook look)
    {
        _material = material;
        void Give(string name, string code) => material.SetShaderParameter(name, new Color(code) is var color ? new Vector3(color.R, color.G, color.B) : default);
        Give("river_edge", look.RiverEdge);
        Give("river_deep", look.RiverDeep);
        Give("sea_edge", look.SeaEdge);
        Give("sea_middle", look.SeaMiddle);
        Give("sea_deep", look.SeaDeep);
        WaterMesh.Build(this, relief, material);
    }

    public WaterView()
        : this(null!, null!, null!)
    {
    }

    public override void _Process(double delta)
    {
        if (_isLiving != Picture.Details.HasLivingWater)
        {
            _isLiving = Picture.Details.HasLivingWater;
            _material.SetShaderParameter("living", _isLiving.Value);
        }
    }
}
