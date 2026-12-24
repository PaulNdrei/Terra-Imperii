using System.Numerics;

namespace Terra.Play.Maps.Drawing;

/// <summary>Where the land lies on the sheet, and how large the signs are.</summary>
/// <param name="Side">The pixels of the sheet on each side.</param>
/// <param name="IsSmall">A picture for a card: few large signs, and the land goes to its edge.</param>
internal sealed record MapFrame(int Side, bool IsSmall)
{
    /// <summary>The part of a large sheet between its edge and the land.</summary>
    public const float Rim = 0.062f;

    /// <summary>The pixels of one unit. A sheet has 1000 of them on each side.</summary>
    public float Unit => Side / 1000f;

    /// <summary>The pixels of one unit of a sign.</summary>
    public float Sign => Unit * (IsSmall ? 3.1f : 1);

    /// <summary>The pixels of one unit of the pen.</summary>
    public float Pen => Unit * (IsSmall ? 2.6f : 1);

    /// <summary>The first pixel of the land.</summary>
    public float Start => IsSmall ? 0 : Rim * Side;

    public float End => Side - Start;

    /// <summary>The pixels of one cell of <see cref="Fields"/>.</summary>
    public float Cell => (End - Start) / Fields.Side;

    /// <summary>The pixel of a place of the land.</summary>
    public Vector2 On(Vector2 place) => new Vector2(Start) + (place * (End - Start));

    /// <summary>The place of the land under a pixel.</summary>
    public Vector2 Under(Vector2 pixel) => (pixel - new Vector2(Start)) / (End - Start);
}
