namespace Terra.Sim.Core;

/// <summary>
/// The work that people already did on a thing: cuts in a tree, a construction site, or the batch in a workshop.
/// It belongs to the thing, so another person can go on with it. An average adult does 100 in a tick.
/// </summary>
public sealed record WorkDone(int Amount);
