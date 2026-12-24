using Terra.Sim.Core;

namespace Terra.Play.Maps.Drawing;

/// <summary>
/// Draws the land of a world as an old map, north up. The page of a new game shows it. The hand reads the real
/// land and not a picture of it, so a drawing never promises a coast that the player does not get. The same land always
/// gives the same drawing. It keeps what it read, so another style of the same land is quick.
/// </summary>
public sealed class LandDrawing
{
    /// <summary>The side of the large map in pixels. It stays sharp on the largest screen.</summary>
    public const int LargeSide = 1024;

    /// <summary>The side of the picture for a card. It has its own few signs, because a large map made small is only dust.</summary>
    public const int SmallSide = 144;

    /// <summary>The part of a large map between its edge and the land, on each side.</summary>
    public const double Rim = MapFrame.Rim;

    private readonly LandChart _chart;

    /// <param name="world">A world with its land and its trees.</param>
    public LandDrawing(World world)
    {
        _chart = new(world);
        Room = new(_chart);
    }

    /// <summary>The color of the bare paper, such as "efdcb2". The names on a map have an edge of it.</summary>
    public static string PaperOf(MapStyle style)
    {
        var paper = MapLook.Of(style).Paper * 255;
        return $"{(int)MathF.Round(paper.X):x2}{(int)MathF.Round(paper.Y):x2}{(int)MathF.Round(paper.Z):x2}";
    }

    /// <summary>What a mark on the large map may cover.</summary>
    public MapRoom Room { get; }

    /// <summary>The large map, as rows of red, green, blue and cover bytes from the north-west corner. Its worn edge covers less.</summary>
    public byte[] Large(MapStyle style, int side = LargeSide) => Draw(MapLook.Of(style), new(side, false));

    /// <summary>The picture for a card, in the same form.</summary>
    public byte[] Small(MapStyle style, int side = SmallSide) => Draw(MapLook.Of(style), new(side, true));

    private byte[] Draw(MapLook look, MapFrame frame)
    {
        var hand = new MapHand(new(frame.Side, frame.Pen), _chart, look, frame);
        PaperHand.Lay(hand);
        hand.Sheet.Keep((int)frame.Start, (int)frame.End);
        PaperHand.Wash(hand);
        WaterHand.Draw(hand);
        new LandHand(hand).Draw();
        if (!frame.IsSmall)
        {
            SeaSigns.Draw(hand);
        }
        hand.Sheet.Keep(0, frame.Side);
        if (!frame.IsSmall)
        {
            BorderHand.Draw(hand);
        }
        PaperHand.Tear(hand);
        return hand.Sheet.Bytes();
    }
}
