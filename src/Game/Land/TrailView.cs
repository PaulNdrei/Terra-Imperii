using Godot;
using Terra.Play.Trails;
using Terra.Sim.Trails;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Land;

/// <summary>
/// Shows where people wore the grass away. The ground, the grass and the small plants read one picture of the whole map.
/// It holds the wear of a moment ago and the wear of now, and goes slowly from one to the other.
/// </summary>
internal sealed partial class TrailView(SimWorld world, int size) : Node
{
    private const float ChangeSeconds = 6;
    private static readonly StringName Change = "worn_change";

    private byte[] _worn = [];
    private byte[] _pixels = [];
    private ImageTexture? _picture;
    private long _seen;
    private float _change = 1;

    public override void _Ready()
    {
        _seen = world.Revision<WornGround>();
        _worn = WornPicture.Paint(WornGround.Of(world), size);
        _pixels = new byte[_worn.Length * 2];
        _picture = ImageTexture.CreateFromImage(Next(_worn));
        RenderingServer.GlobalShaderParameterSet("worn_map", _picture);
        RenderingServer.GlobalShaderParameterSet("worn_length", size * Relief.Cell);
        RenderingServer.GlobalShaderParameterSet(Change, 1f);
    }

    public override void _Process(double delta)
    {
        if (_change < 1)
        {
            _change = Mathf.Min(_change + ((float)delta / ChangeSeconds), 1);
            RenderingServer.GlobalShaderParameterSet(Change, _change);
        }
        else if (world.Revision<WornGround>() is var now && now != _seen)
        {
            _seen = now;
            _picture!.Update(Next(WornPicture.Paint(WornGround.Of(world), size)));
            _change = 0;
            RenderingServer.GlobalShaderParameterSet(Change, 0f);
        }
    }

    // Red is the wear before the change, and green is the wear after it.
    private Image Next(byte[] worn)
    {
        for (var i = 0; i < worn.Length; i++)
        {
            (_pixels[i * 2], _pixels[(i * 2) + 1]) = (_worn[i], worn[i]);
        }
        _worn = worn;
        return Image.CreateFromData(size, size, false, Image.Format.Rg8, _pixels);
    }
}
