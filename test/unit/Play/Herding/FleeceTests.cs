using Terra.Play.Herding;
using Terra.Sim.Core;
using Terra.Sim.Herding;
using Xunit;

namespace Terra.Play.Tests.Herding;

public sealed class FleeceTests
{
    [Fact]
    public void A_sheep_that_gave_its_wool_does_not_get_it_back_at_once()
    {
        const long Summer = (Calendar.TicksPerYear * 3) + (Calendar.TicksPerYear * 2 / 5);
        var flock = new Flock(12, new(0, 0), Flocks.FullFleece, 0, 3, 5);
        Assert.Equal((1, 0), (Fleeces.Gone(flock, 4, Summer), Fleeces.Gone(flock, 5, Summer)));

        // All are shorn, and then the wool of all grows. In the next year, all have wool again.
        Assert.Equal((1, 1), (Fleeces.Gone(flock with { Shorn = 12, Fleece = 0 }, 0, Summer), Fleeces.Gone(flock with { Shorn = 12, Fleece = 0 }, 11, Summer)));
        Assert.Equal(0.5f, Fleeces.Gone(flock with { Shorn = 12, Fleece = Flocks.FullFleece / 4 }, 0, Summer));
        Assert.Equal(0, Fleeces.Gone(flock, 0, Summer + Calendar.TicksPerYear));
    }
}
