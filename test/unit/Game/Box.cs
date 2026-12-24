using Godot;

namespace Terra.Game.Tests;

/// <summary>A box with any turn.</summary>
/// <param name="Place">Its middle and its turn.</param>
/// <param name="Half">Half of its sides.</param>
internal sealed record Box(Transform3D Place, Vector3 Half)
{
    public Vector3 Middle => Place.Origin;

    private Vector3[] Ways { get; } = [Place.Basis.X, Place.Basis.Y, Place.Basis.Z];

    public bool Crosses(Vector3[] triangle)
    {
        Vector3[] sides = [triangle[1] - triangle[0], triangle[2] - triangle[1], triangle[0] - triangle[2]];
        return !Ways.Append(sides[0].Cross(sides[1])).Concat(sides.SelectMany(side => Ways.Select(side.Cross)))
            .Any(way => IsApart(way, triangle.Min(point => point.Dot(way)), triangle.Max(point => point.Dot(way))));
    }

    public bool Crosses(Box other) =>
        !Ways.Concat(other.Ways).Concat(Ways.SelectMany(way => other.Ways.Select(way.Cross)))
            .Any(way => IsApart(way, other.Middle.Dot(way) - other.Shadow(way), other.Middle.Dot(way) + other.Shadow(way)));

    private float Shadow(Vector3 way) => Ways.Select((side, axis) => Math.Abs(side.Dot(way)) * Half[axis]).Sum();

    private bool IsApart(Vector3 way, float low, float high) =>
        way.LengthSquared() > 1e-8f && (low > Middle.Dot(way) + Shadow(way) || high < Middle.Dot(way) - Shadow(way));
}
