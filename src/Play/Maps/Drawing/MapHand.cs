using System.Numerics;

namespace Terra.Play.Maps.Drawing;

/// <summary>What each part of the work on one map shares.</summary>
internal sealed record MapHand(Sheet Sheet, LandChart Chart, MapLook Look, MapFrame Frame)
{
    public HandDice Dice { get; } = new();

    /// <summary>The value of a field under a pixel.</summary>
    public float At(float[] field, Vector2 pixel) => Fields.At(field, Frame.Under(pixel));

    /// <summary>A distance of a field under a pixel, in units.</summary>
    public float Away(float[] field, Vector2 pixel) => At(field, pixel) * Frame.Cell / Frame.Unit;

    /// <summary>A place on the land, anywhere.</summary>
    public Vector2 Anywhere() => new(Dice.Between(Frame.Start, Frame.End), Dice.Between(Frame.Start, Frame.End));

    public List<Vector2> On(IEnumerable<Vector2> places) => [.. places.Select(Frame.On)];
}
