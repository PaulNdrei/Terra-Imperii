using Godot;
using Terra.Game.Farms;
using Terra.Game.Land;
using Terra.Play.Maps;
using Terra.Sim.Terrain;
using Xunit;
using SimLand = Terra.Sim.Terrain.Land;

namespace Terra.Game.Tests;

public sealed class PlantTests
{
    private const float Cell = Relief.Cell;

    public static TheoryData<string> Maps => [.. NewGame.Maps, "12", "2"];

    /// <summary>A field in each part of the map where something can grow. Nothing may stand in a plot after that.</summary>
    [Theory]
    [MemberData(nameof(Maps))]
    public void No_plant_grows_on_a_plot(string map)
    {
        var world = NewGame.Create(ulong.TryParse(map, out var seed) ? GameChoices.Land(seed) : GameChoices.At(map), []);
        var land = world.All<SimLand>()[0].Component;
        var relief = new Relief(land);
        var kinds = new GroundKinds(relief, LandCharacter.Of(land));
        var plots = Plots(land).ToHashSet();
        var bare = new float[relief.Size * relief.Size];
        var cleared = new float[bare.Length];
        foreach (var plot in plots)
        {
            GroundCover.Fill(relief, cleared, GroundCover.Outline(plot));
        }
        Assert.NotEmpty(OnPlots(relief, kinds, bare, plots));
        Assert.Empty(OnPlots(relief, kinds, cleared, plots));
    }

    [Fact]
    public void The_soil_of_a_field_also_covers_a_hole_between_its_plots()
    {
        var field = Enumerable.Range(0, 25).Select(i => new Cell(i % 5, i / 5)).Where(cell => cell != new Cell(2, 2)).ToList();
        var covered = Patch.Covered(field, FieldView.Spread).ToHashSet();
        Assert.Contains(new(2, 2), covered);
        Assert.Equal(25, covered.Count);
    }

    // Fields of 5 by 4 cells, with a wide place between them.
    private static IEnumerable<Cell> Plots(SimLand land) =>
        from row in Enumerable.Range(0, land.Rows)
        from column in Enumerable.Range(0, land.Columns)
        where column % 24 < 5 && row % 24 < 4 && land.GroundAt(column * SimLand.CellSize, row * SimLand.CellSize) == Ground.Grass
        select new Cell(column, row);

    private static List<string> OnPlots(Relief relief, GroundKinds kinds, float[] cleared, HashSet<Cell> plots)
    {
        var (side, wood) = (Undergrowth.Tiles(relief), new float[relief.Size * relief.Size]);
        return
        [
            .. Enumerable.Range(0, side * side).AsParallel()
                .SelectMany(tile => Undergrowth.Find(relief, kinds, wood, cleared, tile % side, tile / side))
                .Where(plant => plots.Contains(new(Mathf.FloorToInt(plant.Copy.Place.X / Cell), Mathf.FloorToInt(plant.Copy.Place.Z / Cell))))
                .Select(plant => $"{plant.Kind} at {plant.Copy.Place}"),
        ];
    }
}
