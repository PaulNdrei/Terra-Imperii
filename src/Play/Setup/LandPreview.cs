using Terra.Play.Maps;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Terrain;

namespace Terra.Play.Setup;

/// <summary>A place on the picture of a land, from 0 to 1 from the west and from the north.</summary>
public readonly record struct Spot(double East, double South);

/// <summary>The land of a game before it begins: its picture from above, and where each city starts.</summary>
/// <param name="Side">The pixels on each side of the picture.</param>
/// <param name="Pixels">Rows of red, green and blue bytes, from the north-west corner.</param>
/// <param name="Mine">The first huts of the player.</param>
/// <param name="Neighbors">Where the other cities would start. Their number is the room of the land.</param>
public sealed record LandPreview(int Side, IReadOnlyList<byte> Pixels, Spot Mine, IReadOnlyList<Spot> Neighbors)
{
    /// <summary>
    /// Makes the real land, so the picture never promises something else. It takes about half a second. The places of
    /// the neighbors do not depend on their people or their number, so one preview is enough for each choice.
    /// </summary>
    /// <param name="choices">Only the land of them counts.</param>
    /// <param name="most">The most pixels on each side. More than one for each cell would tear the rivers and the woods.</param>
    public static LandPreview Of(GameChoices choices, int most)
    {
        var world = NewGame.Create(choices with { Neighbors = [.. Enumerable.Repeat(Civilization.Rome, GameChoices.MostNeighbors)] }, []);
        var land = world.All<Land>()[0].Component;
        Spot At(Position place) => new((double)place.X / (land.Columns * Land.CellSize), (double)place.Z / (land.Rows * Land.CellSize));
        var side = Math.Min(most, land.Columns);
        return new(side, LandPainter.Paint(world, side), At(land.Start), [.. world.All<City>().Select(item => At(item.Component.Middle))]);
    }
}
