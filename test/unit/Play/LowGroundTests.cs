using Terra.Play.Details;

namespace Terra.Play.Tests;

public class LowGroundTests
{
    // A plain at 60 m with one deep valley around x = 500.
    private static readonly LowGround Land = new((x, _) => Math.Abs(x - 500) < 20 ? 8 : 60, 0, 1000);

    [Fact]
    public void On_a_hill_a_shadow_ends_at_the_ground_and_not_at_the_sea() =>
        Assert.InRange(Land.Near(100, 100, 150), 55, 60);

    [Fact]
    public void A_valley_in_reach_counts() => Assert.InRange(Land.Near(300, 100, 190), 3, 8);

    [Fact]
    public void Outside_the_known_land_the_nearest_edge_counts() => Assert.InRange(Land.Near(-400, 2000, 100), 55, 60);
}
