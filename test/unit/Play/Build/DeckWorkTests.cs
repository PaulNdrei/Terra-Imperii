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
    public void Each_piece_rests_on_a_finished_one_and_the_builders_have_a_floor()
    {
        var work = Work(12);
        for (var i = 0; i <= 1_000; i++)
        {
            var progress = i / 1000f;
            bool Is(DeckPart part, int span) => work.Pieces.Where(piece => piece.Part == part && piece.Span == span).All(piece => work.Done(piece, progress) >= 1);
            foreach (var piece in work.Pieces.Where(piece => work.Done(piece, progress) > 0))
            {
                Assert.True(piece.Part switch
                {
                    DeckPart.Beams => piece.Span == 0 || Is(DeckPart.Cap, piece.Span - 1),
                    DeckPart.Rail => Is(DeckPart.Cap, piece.Span) && Is(DeckPart.Floor, piece.Span),
                    _ => Is(piece.Part - 1, piece.Span),
                });

                // The people who hit the piles stand on the last board beside them.
                if (piece.Part == DeckPart.Piles && work.Done(piece, progress) < 1)
                {
                    Assert.Equal((piece.To, piece.To, null), (work.FloorTo(progress), work.PostsAt(progress), work.NailsAt(progress)));
                }
            }
            Assert.InRange(work.PostsAt(progress), 0, work.FloorTo(progress));
            Assert.InRange(work.NailsAt(progress) ?? 0, 0, work.FloorTo(progress));
        }
        Assert.DoesNotContain(work.Pieces, piece => work.Done(piece, 0) > 0);
        Assert.All(work.Pieces, piece => Assert.Equal(1, work.Done(piece, 1)));
        Assert.Equal((24f, 22f, 18f), (work.FloorTo(1), work.PostsAt(1), work.PostsBefore(22)));
    }

    [Fact]
    public void The_floor_grows_board_by_board()
    {
        var work = Work(12);
        var ends = Enumerable.Range(0, 1_001).Select(i => work.FloorTo(i / 1000f)).ToArray();
        Assert.Equal(ends.Order(), ends);
        Assert.Equal(work.Pieces.Where(piece => piece.Part == DeckPart.Floor).Sum(work.Boards) + 1, ends.Distinct().Count());

        // Two stops in each of the seven spans, and nobody goes back.
        var stops = Enumerable.Range(0, 1_001).Select(i => work.NailsAt(i / 1000f)).OfType<float>().ToArray();
        Assert.Equal(stops.Order(), stops);
        Assert.InRange(stops.Distinct().Count(), 7, 3 * 7);
    }
}
