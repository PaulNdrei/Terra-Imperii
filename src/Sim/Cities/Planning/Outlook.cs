using Terra.Sim.Core;
using Terra.Sim.Living;
using Terra.Sim.Work;

namespace Terra.Sim.Cities.Planning;

/// <summary>What a city sees when it plans: its state now, and what is likely in the next days.</summary>
internal sealed class Outlook(World world, int city, Mayor mayor, Plans plans, Woods woods)
{
    /// <summary>The people who will soon live here, in the beds that are ready or on a site.</summary>
    public int Ahead { get; } = Ownership.All<Needs>(world, city).Count + (woods is null ? mayor.SpareBeds : 0);

    /// <summary>From 0 to 100.</summary>
    public int Of(Fear fear) => fear == Fear.None || plans.DaysAhead < 0 ? 0 : -1;
}
