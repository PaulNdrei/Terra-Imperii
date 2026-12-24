using Godot;
using Terra.Game.Land;
using Terra.Play.Water;
using Terra.Sim.Terrain;

namespace Terra.Game.Water;

/// <summary>
/// The holes of the canals in the ground. The land of the rules never changes, and its mesh is one point for each two
/// metres. So the shader leaves out the pixels of a ditch, and <see cref="CanalView"/> puts the ditch there.
/// </summary>
internal sealed class DitchHoles(Relief relief)
{
    private const byte Ditch = 16;
    private const byte Beside = 32;

    private readonly int _columns = relief.Land.Columns;
    private readonly int _rows = relief.Land.Rows;
    private List<TerrainMesh.Piece> _pieces = [];
    private Material? _whole;
    private ShaderMaterial? _dug;
    private ImageTexture? _map;
    private ChannelShape? _shape;
    private HashSet<Cell> _bridges = [];

    public void Begin(List<TerrainMesh.Piece> pieces, Material whole, ShaderMaterial dug)
    {
        (_pieces, _whole, _dug) = (pieces, whole, dug);
        _dug.SetShaderParameter("ditch_map", _map = ImageTexture.CreateFromImage(Picture(new byte[_columns * _rows])));
    }

    public void Show(ChannelShape shape, HashSet<Cell> bridges)
    {
        (_shape, _bridges) = (shape, bridges);
        var bytes = new byte[_columns * _rows];
        var tiles = new HashSet<(int, int)>();
        const int tile = 16;
        foreach (var (cell, ways) in shape.Cells)
        {
            for (var i = 0; i < 9; i++)
            {
                var (c, r) = (cell.C + (i % 3) - 1, cell.R + (i / 3) - 1);
                if (c >= 0 && r >= 0 && c < _columns && r < _rows)
                {
                    bytes[(r * _columns) + c] |= i == 4 ? (byte)((byte)ways | Ditch) : Beside;
                    tiles.Add((c / tile, r / tile));
                }
            }
        }
        _map?.Update(Picture(bytes));
        foreach (var piece in _pieces)
        {
            var isDug = tiles.Any(at => (at.Item1 * tile) + tile > piece.Column && at.Item1 * tile < piece.Column + piece.Cells
                && (at.Item2 * tile) + tile > piece.Row && at.Item2 * tile < piece.Row + piece.Cells);
            piece.Node.MaterialOverride = isDug ? _dug : _whole;
        }
    }

    /// <summary>The height below a foot.</summary>
    public float FloorAt(float x, float z, float ground) =>
        _shape is null || _bridges.Contains(new(Mathf.FloorToInt(x / Relief.Cell), Mathf.FloorToInt(z / Relief.Cell)))
            ? ground
            : (float)(_shape.FloorAt(x, z, ground) ?? ground);

    /// <summary>The height of the water around a foot in a canal, or null outside. A dry canal has it far below.</summary>
    public float? WaterAt(float x, float z) =>
        _shape is null || _bridges.Contains(new(Mathf.FloorToInt(x / Relief.Cell), Mathf.FloorToInt(z / Relief.Cell))) ? null
            : _shape.At(x, z) is { Side: < ChannelShape.Edge } point ? point.HasWater ? (float)point.Level : float.MinValue
            : null;

    private Image Picture(byte[] bytes) => Image.CreateFromData(_columns, _rows, false, Image.Format.R8, bytes);
}
