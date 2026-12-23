using Terra.Sim.Core;

namespace Terra.Sim.Combat;

/// <summary>A direction with a length of about 1,000. The rules know no angle, because an angle needs fractions.</summary>
internal readonly record struct Aim(int X, int Z)
{
    public const int One = 1_000;

    /// <summary>The direction from one place to another. It is (0, 0) when both are the same.</summary>
    public static Aim From(Position from, Position to)
    {
        long dx = to.X - from.X;
        long dz = to.Z - from.Z;
        var length = WholeMath.Root((dx * dx) + (dz * dz));
        return length == 0 ? default : new((int)(dx * One / length), (int)(dz * One / length));
    }

    /// <summary>A quarter turn to the side.</summary>
    public Aim Side => new(-Z, X);

    public Aim Back => new(-X, -Z);

    public Position Ahead(Position from, int distance) =>
        new(from.X + (int)((long)X * distance / One), from.Z + (int)((long)Z * distance / One));

    /// <summary>From 1,000 for the same direction to -1,000 for the opposite one. At 60 degrees it is 500.</summary>
    public int Along(Aim other) => ((X * other.X) + (Z * other.Z)) / One;

    public static int Apart(Position a, Position b)
    {
        long dx = a.X - b.X;
        long dz = a.Z - b.Z;
        return (int)WholeMath.Root((dx * dx) + (dz * dz));
    }
}
