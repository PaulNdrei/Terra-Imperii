using Terra.Play.Time;
using Terra.Sim.Core;
using Xunit;

namespace Terra.Play.Tests;

public sealed class DayHourTests
{
    [Theory]
    [InlineData(0, DayHour.Morning)]
    [InlineData(Calendar.TicksPerDay * 2 / 3, DayHour.Dusk)]
    [InlineData(Calendar.TicksPerDay * 7, DayHour.Morning)]
    public void The_day_starts_in_the_morning_and_the_night_is_its_last_third(int tick, double hour) =>
        Assert.Equal(hour, DayHour.At(tick), 6);

    [Fact]
    public void The_clock_goes_forward_with_no_jump()
    {
        var before = DayHour.At(0);
        for (var tick = 1; tick <= Calendar.TicksPerDay; tick++)
        {
            var now = DayHour.At(tick);
            var step = (now - before + 24) % 24;
            Assert.InRange(step, 0.001, 0.007);
            before = now;
        }
    }
}
