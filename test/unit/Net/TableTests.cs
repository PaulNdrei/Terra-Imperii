using Xunit;

namespace Terra.Net.Tests;

// The table gives every other test its time. When a busy computer changes that time, a good test fails.
public sealed class TableTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(10)]
    public void A_city_arrives_at_the_same_time_on_a_fast_and_on_a_slow_computer(int millisecondsOfEachMove)
    {
        using var table = new Table();
        table.Join();
        while (table.Guests[0].Clock is null && table.Time.Seconds < 60)
        {
            table.Move();
            Thread.Sleep(millisecondsOfEachMove);
        }
        Assert.Equal(0.5, table.Time.Seconds, 0.01);
    }
}
