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
        Paint(material, look);
        Give(material, "sea_edge", look.SeaEdge);
        Give(material, "sea_middle", look.SeaMiddle);
        Give(material, "sea_deep", look.SeaDeep);
        WaterMesh.Build(this, relief, material);
    }

    /// <summary>The colors of the river, also for a canal.</summary>
    public static void Paint(ShaderMaterial material, WaterLook look)
    {
        Give(material, "river_edge", look.RiverEdge);
        Give(material, "river_deep", look.RiverDeep);
    }

    public override void _Process(double delta)
    {
        if (_isLiving != Picture.Details.HasLivingWater)
        {
            _isLiving = Picture.Details.HasLivingWater;
            _material.SetShaderParameter("living", _isLiving.Value);
        }
    }

    private static void Give(ShaderMaterial material, string name, string code)
    {
        var color = new Color(code);
        material.SetShaderParameter(name, new Vector3(color.R, color.G, color.B));
    }
}
