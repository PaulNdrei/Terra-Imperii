using Terra.Sim.Core;
using Terra.Sim.Herding;

namespace Terra.Play.Herding;

/// <summary>The wool that each sheep of the picture shows.</summary>
public static class Fleeces
{
    /// <summary>How much wool is gone, from 0 for a thick sheep to 1 for a shorn one.</summary>
    public static float Gone(Flock flock, int sheep, long now)
    {
        // The rules count the wool of the whole flock. When the shepherd stops in the middle, the first sheep stay without it.
        var isPart = flock.ShornIn == (int)(now / Calendar.TicksPerYear) && flock.Shorn < flock.Count;
        return isPart && sheep < flock.Shorn ? 1 : Math.Clamp(1 - (flock.Fleece * 2f / Flocks.FullFleece), 0, 1);
    }
}
