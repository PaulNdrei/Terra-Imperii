using Terra.Play.Time;
using Xunit;

namespace Terra.Play.Tests;

public sealed class RingPaceTests
{
    [Fact]
    public void Many_works_that_end_together_give_one_large_ring_and_small_ones()
    {
        var pace = new RingPace();
        Assert.Equal(1, pace.Next(5));
        Assert.All(Enumerable.Range(0, 10), i => Assert.Equal(RingPace.Small, pace.Next(5 + (i * 1.5))));
    }

    [Fact]
    public void A_busy_city_still_gets_a_large_ring_from_time_to_time()
    {
        var pace = new RingPace();
        var large = Enumerable.Range(0, 120).Count(second => pace.Next(second) == 1);
        Assert.Equal(6, large);
    }
}
