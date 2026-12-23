namespace Terra.Sim.Terrain;

/// <summary>A rock that sticks out of stone ground. Its entity also has a <see cref="Core.Position"/>.</summary>
/// <param name="SizePermille">The size in thousandths of the normal size.</param>
/// <param name="Turn">The turn around the vertical axis, in degrees from 0 to 359.</param>
public sealed record StoneOutcrop(int SizePermille, int Turn);
