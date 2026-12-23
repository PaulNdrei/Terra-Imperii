namespace Terra.Sim.Terrain;

public enum TreeKind : byte
{
    Broadleaf,
    Pine,
}

/// <summary>A tree. Its entity also has a <see cref="Core.Position"/>.</summary>
/// <param name="Kind">The kind of tree.</param>
/// <param name="SizePermille">The size in thousandths of the normal size.</param>
/// <param name="Turn">The turn around the vertical axis, in degrees from 0 to 359.</param>
public sealed record Tree(TreeKind Kind, int SizePermille, int Turn);
