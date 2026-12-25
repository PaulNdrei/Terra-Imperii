using Terra.Play.Build;
using Terra.Sim.Buildings;
using Xunit;

namespace Terra.Play.Tests.Build;

public sealed class DeckWorkTests
{
    private static DeckWork Work(int length) => new(new(BuildingType.Footbridge, 10, 10, 1) { Length = length });

    [Theory]
    [InlineData(3, 3)]
    [InlineData(7, 4)]
    [InlineData(12, 7)]
    public void The_spans_fill_the_bridge_from_end_to_end(int length, int spans)
    {
        var floors = Work(length).Pieces.Where(piece => piece.Part == DeckPart.Floor).ToArray();
        Assert.Equal(spans, floors.Length);
        Assert.Equal((0f, length * 2f), (floors[0].From, floors[^1].To));
        Assert.All(floors.Zip(floors.Skip(1)), pair => Assert.Equal(pair.First.To, pair.Second.From));
        Assert.All(floors, floor => Assert.InRange(floor.To - floor.From, 1.9f, 5.1f));
    }
}
