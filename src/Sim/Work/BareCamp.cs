namespace Terra.Sim.Work;

/// <summary>
/// A wood camp of the first city with no tree that its people can cut. The notices look for the trees each ten seconds
/// and write it here, because that search is too slow for a panel.
/// </summary>
public sealed record BareCamp;
