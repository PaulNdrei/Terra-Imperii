using Terra.Play.Trails;
using Terra.Sim.Terrain;
using Terra.Sim.Trails;
using Xunit;

namespace Terra.Play.Tests.Trails;

public sealed class WornPictureTests
{
    private const int Size = 40;

    private static byte[] Paint(int wear, params Cell[] cells) => new WornPicture(Size).Paint(
        new([.. cells.GroupBy(WornPatch.NumberOf).Select(group =>
        {
            var values = new int[WornPatch.Side * WornPatch.Side];
            foreach (var cell in group)
            {
                values[WornPatch.PlaceOf(cell)] = wear;
            }
            return new WornPatch(group.Key, values);
        })]));

    private static int At(byte[] picture, int c, int r) => picture[(r * Size) + c];

    // The row 16 is the border between two patches.
    private static Cell[] Row(int r) => [.. Enumerable.Range(5, 25).Select(c => new Cell(c, r))];

    [Fact]
    public void A_path_has_soft_sides()
    {
        var picture = Paint(WornGround.Most, Row(16));
        Assert.InRange(At(picture, 16, 16), 180, 255);
        Assert.InRange(At(picture, 16, 15), 60, 140);
        Assert.Equal(At(picture, 16, 15), At(picture, 16, 17));
        Assert.Equal(0, At(picture, 16, 14));
    }

    [Fact]
    public void Little_wear_shows_less_than_much_wear() => Assert.True(At(Paint(300, Row(8)), 16, 8) < At(Paint(700, Row(8)), 16, 8));

    [Fact]
    public void A_way_is_clear_in_a_place_where_people_walk_everywhere()
    {
        var values = new int[WornPatch.Side * WornPatch.Side];
        for (var i = 0; i < values.Length; i++)
        {
            values[i] = i / WornPatch.Side == 8 ? 800 : 400;
        }
        var town = new WornPicture(Size).Paint(new([new WornPatch(0, values)]));
        Assert.True(At(town, 8, 8) > 2 * At(town, 8, 4), $"{At(town, 8, 8)} and {At(town, 8, 4)}");
        Assert.InRange(At(town, 8, 4), 20, 110);
    }

    [Fact]
    public void No_flower_blooms_on_a_path_and_each_one_beside_it_does()
    {
        var picture = Paint(WornGround.Most, Row(16));
        bool Is(float x, float z) => WornPicture.HasFlowers(picture, Size, x, z);
        Assert.False(Is(33, 33));
        Assert.True(Is(33, 25));
        Assert.True(Is(-500, 33) && Is(33, 5_000));
    }

    [Fact]
    public void The_painter_forgets_the_last_picture()
    {
        var painter = new WornPicture(Size);
        var first = painter.Paint(new([new WornPatch(0, [.. Enumerable.Repeat(800, WornPatch.Side * WornPatch.Side)])]));
        Assert.All(painter.Paint(WornGround.None), value => Assert.Equal(0, value));
        Assert.Contains(first, value => value > 0);
    }

    [Fact]
    public void Nothing_of_the_path_shows_outside_the_map()
    {
        // The card repeats the last point of the picture for ever.
        var picture = Paint(WornGround.Most, [.. Row(0), .. Row(Size - 1), new(0, 20), new(Size - 1, 20), new(Size + 3, 20)]);
        for (var i = 0; i < Size; i++)
        {
            Assert.Equal((0, 0, 0, 0), (At(picture, i, 0), At(picture, i, Size - 1), At(picture, 0, i), At(picture, Size - 1, i)));
        }
    }
}
