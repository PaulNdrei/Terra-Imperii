using Terra.Sim.Core;
using Terra.Sim.Terrain;

namespace Terra.Sim.Buildings;

/// <summary>
/// The height of a floor over the ground. The screen bends the model of a bridge with the same numbers, so the feet are
/// always on it.
/// </summary>
public static class Floors
{
    /// <summary>
    /// The height of the floor at a place on it, in millimetres. At both ends it is the ground, so nobody jumps there, and
    /// in the middle it is highest.
    /// </summary>
    public static int HeightAt(Land land, Building building, int x, int z)
    {
        var deck = building.Kind.Deck!;
        long length = building.Kind.Depth * Land.CellSize;
        var along = Math.Clamp(building.Turn switch
        {
            0 => ((building.Row + building.Rows) * Land.CellSize) - z,
            1 => x - (building.Column * Land.CellSize),
            2 => z - (building.Row * Land.CellSize),
            _ => ((building.Column + building.Columns) * Land.CellSize) - x,
        }, 0, length);
        var (front, back) = Ends(land, building);
        var straight = front + ((back - front) * along / length);
        var arch = 4 * along * (length - along) / length * deck.Rise / 1000;
        var rises = WholeMath.Smooth(Math.Min(along, length - along), 0, deck.Ramp * Land.CellSize);
        long ground = land.HeightAt(x, z);
        return (int)(ground + ((straight + arch - ground) * rises / WholeMath.One));
    }

    /// <summary>The ground at the middle of the front end and of the other end.</summary>
    internal static (int Front, int Back) Ends(Land land, Building building)
    {
        var middle = building.Middle;
        var (north, south) = (building.Row * Land.CellSize, (building.Row + building.Rows) * Land.CellSize);
        var (west, east) = (building.Column * Land.CellSize, (building.Column + building.Columns) * Land.CellSize);
        return building.Turn switch
        {
            0 => (land.HeightAt(middle.X, south), land.HeightAt(middle.X, north)),
            1 => (land.HeightAt(west, middle.Z), land.HeightAt(east, middle.Z)),
            2 => (land.HeightAt(middle.X, north), land.HeightAt(middle.X, south)),
            _ => (land.HeightAt(east, middle.Z), land.HeightAt(west, middle.Z)),
        };
    }
}
