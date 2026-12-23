using Terra.Sim.Combat;
using Xunit;

namespace Terra.Sim.Tests.Combat;

public sealed class AttackTimesTests
{
    // A person needs about a quarter of a second to see an attack, and a dodge must begin before the hit.
    [Fact]
    public void Each_attack_gives_the_other_person_time_to_answer()
    {
        foreach (var attack in Enum.GetValues<Attack>())
        {
            var times = AttackTimes.Of(attack);
            Assert.True(times.WindUp >= 500, $"{attack} comes too fast.");
            Assert.True(times.Hit is >= 100 and <= 200);
            Assert.Equal(times.WindUp + times.Hit + times.Recover, times.Total);
        }
    }

    [Fact]
    public void An_attack_with_no_times_is_an_error() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => AttackTimes.Of((Attack)99));
}
