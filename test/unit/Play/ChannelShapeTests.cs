using Terra.Play.Water;
using Terra.Sim.Buildings;
using Terra.Sim.Terrain;
using Terra.Sim.Tests;
using Terra.Sim.Water;
using Xunit;

namespace Terra.Play.Tests;

public sealed class ChannelShapeTests
{
    // The surface of the river is at 4.9 m, and the ground is at 5 m or goes down to the east.
    private static readonly Land Flat = new SmallTown(64, (c, _) => c < 4 ? Ground.River : Ground.Grass).World.All<Land>()[0].Component;
    private static readonly Land Slope = new SmallTown(64, (c, _) => c < 4 ? Ground.River : Ground.Grass, (c, _) => 5_000 - (c * 40)).World.All<Land>()[0].Component;

    private static ChannelShape Shape(Land land, params Cell[] cells)
    {
        var levels = Canals.Levels(land, new(cells));
        return new(land, cells.ToDictionary(cell => cell, cell => new Channel(levels[cell], true)));
    }

    private static Cell[] Row(int from, int to, int row) => [.. Enumerable.Range(from, to - from + 1).Select(c => new Cell(c, row))];

    [Fact]
    public void The_water_has_no_step_from_the_river_to_the_end()
    {
        var shape = Shape(Slope, Row(4, 30, 10));
        var before = shape.At(6.5, 21)!.Value.Level;
        Assert.Equal(4.9, before, 2);
        for (var x = 6.5; x < 61; x += 0.1)
        {
            var point = shape.At(x, 21)!.Value;
            Assert.InRange(before - point.Level, -0.01, 0.1);
            Assert.True(point.FlowX > 0.9 || x > 59.9);
            before = point.Level;
        }
    }

    [Fact]
    public void A_second_mouth_turns_the_water_around()
    {
        // The canal goes away from the river, and then a second end comes back to it.
        Assert.Equal(Ways.East, Shape(Flat, Row(4, 10, 10)).FlowOf(new(7, 10)));
        Cell[] around = [.. Row(4, 14, 10), .. Enumerable.Range(11, 6).Select(r => new Cell(14, r)), .. Row(4, 13, 16)];
        Assert.Equal((Ways.South, Ways.North), (Shape(Flat, around).FlowOf(new(14, 11)), Shape(Flat, around).FlowOf(new(14, 15))));
    }

    [Fact]
    public void A_stair_of_cells_is_one_straight_ditch()
    {
        var stair = Enumerable.Range(0, 12).Select(i => new Cell(4 + ((i + 1) / 2), 10 + (i / 2))).ToArray();
        var shape = Shape(Flat, stair);
        // The line goes through the middle of each border, so it never touches the middle of a cell.
        Assert.All(stair.Skip(2).Take(8), cell => Assert.Equal(0.707, shape.At((cell.C * 2) + 1, (cell.R * 2) + 1)!.Value.Side, 0.01));
    }

    [Fact]
    public void The_ditch_opens_into_the_river_and_nowhere_else()
    {
        var shape = Shape(Flat, Row(4, 10, 10));
        Assert.Equal(Ways.West | Ways.East, shape.WaysOf(new(4, 10)));
        Assert.Equal(Ways.West, shape.WaysOf(new(10, 10)));
        Assert.True(shape.Has(new(3, 10)));
        Assert.False(shape.Has(new(-2, 10)));

        // Along the river, only the end is open.
        Cell[] along = [.. Enumerable.Range(10, 6).Select(r => new Cell(4, r))];
        Assert.Equal(2, Shape(Flat, along).Cells.Select(item => item.Cell).Except(along).GroupBy(cell => cell.R).Count());
        // A ring has no end, and it opens once.
        Cell[] ring = [new(4, 10), new(5, 10), new(6, 10), new(6, 11), new(6, 12), new(5, 12), new(4, 12), new(4, 11)];
        Assert.Single(Shape(Flat, ring).Cells.Select(item => item.Cell).Except(ring).GroupBy(cell => cell.R));
    }

    [Fact]
    public void The_bank_covers_the_edge_of_the_ground_and_the_bed_is_under_the_water()
    {
        var shape = Shape(Flat, Row(4, 20, 10));
        double Height(double z) => ChannelShape.HeightOf(shape.At(25, z)!.Value, 5);
        Assert.Equal(4.8 - ChannelShape.Depth, Height(21), 2);
        Assert.InRange(Height(21 + ChannelShape.Cut), 5, 5.15);
        Assert.InRange(Height(21 + 1.1), 5.05, 5.15);
        Assert.True(Height(21 + ChannelShape.Edge) < 5);
        Assert.Equal(4.8 - ChannelShape.Depth, shape.FloorAt(25, 21, 5)!.Value, 2);
        Assert.Null(shape.FloorAt(25, 24, 5));
        Assert.Null(shape.At(25, 30));

        // In the river, the ditch never stands over the ground.
        for (var z = 19.5; z < 22.5; z += 0.1)
        {
            Assert.True(ChannelShape.HeightOf(shape.At(7, z)!.Value, 3) <= 3.001);
        }
    }

    [Fact]
    public void The_player_sees_the_water_of_a_deep_ditch()
    {
        // The ground rises to 6.5 m, and the water of the rules stays at 4.8 m.
        var hill = new SmallTown(64, (c, _) => c < 4 ? Ground.River : Ground.Grass, (c, _) => Math.Min(6_500, 5_000 + (Math.Max(0, c - 4) * 100))).World.All<Land>()[0].Component;
        var shape = Shape(hill, Row(4, 50, 10));
        Assert.Equal(4.9, shape.At(8.1, 21)!.Value.Level, 2);
        Assert.Equal(6, shape.At(99, 21)!.Value.Level, 2);
        for (var x = 7.0; x < 100; x += 0.1)
        {
            Assert.InRange(shape.At(x + 0.1, 21)!.Value.Level - shape.At(x, 21)!.Value.Level, -0.01, 0.01);
        }
    }

    [Fact]
    public void An_empty_canal_has_a_bed_and_no_water()
    {
        var shape = new ChannelShape(Flat, new Dictionary<Cell, Channel> { [new(30, 30)] = new(4_800, false) });
        var point = shape.At(61, 61)!.Value;
        Assert.Equal((0, false, 0), (point.Side, point.HasWater, point.FlowX));
        Assert.Single(shape.Cells);
    }
}
