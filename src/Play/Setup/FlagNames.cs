namespace Terra.Play.Setup;

/// <summary>A flat box in the units of the interface.</summary>
public readonly record struct Box(double Left, double Top, double Right, double Bottom)
{
    public bool Meets(Box other) => Left < other.Right && other.Left < Right && Top < other.Bottom && other.Top < Bottom;
}

/// <summary>Finds the place of the name of each flag on the map of a new game, so that no flag and no name covers another name.</summary>
public static class FlagNames
{
    /// <summary>The height of a line of letters.</summary>
    public const double Line = 21;

    private const double Gap = 2;
    private const double Edge = 3;

    /// <summary>The place that a flag covers, from the foot of its pole: the pole, the cloth and the point.</summary>
    public static Box FlagAt(double x, double y) => new(x - 7, y - 32, x + 26, y + 7);

    /// <summary>The boxes of the names, in the order of the flags.</summary>
    /// <param name="flags">The foot of each pole, and the width of its name.</param>
    /// <param name="side">The side of the map. No name leaves it.</param>
    public static IReadOnlyList<Box> Of(IReadOnlyList<(double X, double Y, double Width)> flags, double side)
    {
        Box[] poles = [.. flags.Select(flag => FlagAt(flag.X, flag.Y))];
        List<Box> names = [];
        for (var i = 0; i < flags.Count; i++)
        {
            var ((x, _, width), pole) = (flags[i], poles[i]);

            // Below is the usual place. The others are for two cities that are near.
            Box At(double left, double top)
            {
                (left, top) = (Math.Clamp(left, Edge, Math.Max(Edge, side - width - Edge)), Math.Clamp(top, Edge, Math.Max(Edge, side - Line - Edge)));
                return new(left, top, left + width, top + Line);
            }
            var beside = pole.Top + 6;
            Box[] places =
            [
                At(x - (width / 2), pole.Bottom + Gap),
                At(pole.Left - width - Gap, beside),
                At(pole.Right + Gap, beside),
                At(x - (width / 2), pole.Top - Line - Gap),
            ];
            names.Add(places.Where(place => !poles.Any(place.Meets) && !names.Any(place.Meets)).DefaultIfEmpty(places[0]).First());
        }
        return names;
    }
}
