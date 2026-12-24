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

    [Fact]
    public void No_piece_hangs_in_the_air_and_no_builder_stands_on_nothing()
    {
        var work = Work(12);
        for (var i = 0; i <= 1_000; i++)
        {
            var now = work.Pieces.Where(piece => work.Stands(piece, i / 1000f)).ToArray();
            bool Has(DeckPart part, int span) => now.Any(piece => piece.Part == part && piece.Span == span);
            foreach (var piece in now)
            {
                var isLast = piece.Span == work.Pieces.Max(other => other.Span);
                Assert.True(piece.Part switch
                {
                    DeckPart.Piles => piece.Span == 0 || Has(DeckPart.Floor, piece.Span - 1),
                    DeckPart.Beams => isLast || Has(DeckPart.Piles, piece.Span),
                    _ => Has(piece.Part - 1, piece.Span),
                });
            }
            Assert.InRange(work.PostsAt(i / 1000f), 0, work.FloorTo(i / 1000f));
        }
        Assert.DoesNotContain(work.Pieces, piece => work.Stands(piece, 0));
        Assert.All(work.Pieces, piece => Assert.True(work.Stands(piece, 1)));
        Assert.Equal((24f, 22f, 18f), (work.FloorTo(1), work.PostsAt(1), work.PostsBefore(22)));
    }
}
