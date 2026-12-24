using System.Numerics;

namespace Terra.Play.Maps.Drawing;

/// <summary>Where the water is on a large map, from 0 to 1 on the whole sheet. A mark asks it, so that it hides no river.</summary>
public sealed class MapWater
{
    private const int Side = 128;

    // The half of the width of a drawn river with its banks, and a little room, on a map with 1000 units.
    private const float River = 12;

    private readonly byte[] _places = new byte[Side * Side];

    internal MapWater(LandChart chart)
    {
        var frame = new MapFrame(1000, false);
        for (var at = 0; at < _places.Length; at++)
        {
            var place = frame.Under(new Vector2((at % Side) + 0.5f, (at / Side) + 0.5f) * 1000 / Side);
            if (place == Vector2.Clamp(place, Vector2.Zero, Vector2.One))
            {
                _places[at] = (byte)(Fields.At(chart.FromRiver, place) * frame.Cell < River ? 2 : Fields.At(chart.Dry, place) < 0.5f ? 1 : 0);
            }
        }
    }

    /// <summary>How much of a box has a river in it, and how much has the sea, from 0 to 1.</summary>
    public (double River, double Sea) In(double left, double top, double right, double bottom)
    {
        int CellOf(double along) => Math.Clamp((int)(along * Side), 0, Side - 1);
        var (rivers, seas, all) = (0, 0, 0);
        for (var row = CellOf(top); row <= CellOf(bottom); row++)
        {
            for (var column = CellOf(left); column <= CellOf(right); column++)
            {
                var kind = _places[(row * Side) + column];
                (rivers, seas, all) = (rivers + (kind == 2 ? 1 : 0), seas + (kind == 1 ? 1 : 0), all + 1);
            }
        }
        return ((double)rivers / all, (double)seas / all);
    }
}
