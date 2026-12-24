using System.Numerics;

namespace Terra.Play.Maps.Drawing;

/// <summary>The mark of a city on a map: a temple, houses with roofs in the color of the city, a wall with a gate, and a flag.</summary>
public static class CityMark
{
    // The units of the drawing. The middle of its foot is at (0, 0).
    private const float Wide = 84;
    private const float Foot = 74;

    /// <summary>Where the foot is, as a share of the height of the drawing.</summary>
    public const float FootShare = Foot / Wide;

    /// <summary>The pixels of the mark, as rows of red, green, blue and cover bytes. The foot is in the middle, at <see cref="FootShare"/>.</summary>
    /// <param name="side">The pixels on each side.</param>
    /// <param name="color">The color of the city, such as "b3452c".</param>
    /// <param name="style">The hand that draws the map below.</param>
    public static byte[] Draw(int side, string color, MapStyle style)
    {
        var (sheet, look, roof) = (new Sheet(side, side / Wide), MapLook.Of(style), MapLook.Color(color));
        var (stone, shade) = (look.Paper * 1.05f, Vector3.Lerp(look.Paper, look.Shade, 0.6f));
        Vector2 At(float x, float y) => new Vector2((Wide / 2) + x, Foot + y) * side / Wide;
        Vector2[] Box(float left, float top, float right, float bottom) => [At(left, bottom), At(left, top), At(right, top), At(right, bottom)];

        // Bare paper around the mark keeps it clear of trees and hills.
        sheet.Ink(Lines.Closed(At(-31, 5), At(-31, -15), At(-18, -28), At(0, -47), At(18, -28), At(31, -15), At(31, 5)), 9, look.Paper, 0.9f, 0.1f, 0);
        sheet.Ink(Lines.Closed(At(0, -45), At(0, -65), At(23, -62), At(20, -54), At(2, -52)), 8, look.Paper, 0.9f, 0.1f, 0);
        foreach (var x in (ReadOnlySpan<float>)[-22, 22])
        {
            sheet.Fill(Box(x - 7.5f, -14, x + 7.5f, -5), stone);
            sheet.Fill(Box(x + 2.5f, -14, x + 7.5f, -5), shade, 0.6f);
            sheet.Ink(Lines.Closed(Box(x - 7.5f, -14, x + 7.5f, -5)), 1.7f, look.Ink, 0.95f, 0.15f, 0);
            Vector2[] tiles = [At(x - 9.5f, -14), At(x - 5, -20), At(x + 5, -20), At(x + 9.5f, -14)];
            sheet.Fill(tiles, roof);
            sheet.Ink(Lines.Closed(tiles), 1.8f, look.Ink, 0.95f, 0.15f, 0);
        }
        sheet.Fill(Box(-13, -29, 13, -5), shade);
        for (var i = 0; i < 4; i++)
        {
            var x = -11 + (i * 7.33f);
            sheet.Fill(Box(x - 1.9f, -29, x + 1.9f, -5), stone);
            sheet.Ink([At(x - 1.9f, -5), At(x - 1.9f, -28)], 1.1f, look.Ink, 0.9f, 0.1f, 0);
            sheet.Ink([At(x + 1.9f, -5), At(x + 1.9f, -28)], 1.3f, look.Ink, 0.9f, 0.1f, 0);
        }
        Vector2[] gable = [At(-17, -28), At(0, -41), At(17, -28)];
        sheet.Fill(gable, roof);
        sheet.Fill([At(-8.5f, -30.5f), At(0, -37), At(8.5f, -30.5f)], stone);
        sheet.Ink(Lines.Closed(gable), 2, look.Ink, 1, 0.1f, 0);
        sheet.Ink([At(0, -41), At(0, -66)], 2.3f, look.Ink, 1, 0.1f, 0);
        Vector2[] flag = [.. Lines.Soft(At(1, -65), At(9, -68), At(17, -64), At(26, -66)), At(21, -59), .. Lines.Soft(At(26, -52), At(17, -50), At(9, -54), At(1, -51))];
        sheet.Fill(flag, roof);
        sheet.Ink(Lines.Closed(flag), 1.8f, look.Ink, 1, 0.1f, 0);
        sheet.Fill(Box(-31, -7, 31, 5), stone);
        sheet.Fill(Box(14, -7, 31, 5), shade, 0.5f);
        sheet.Ink(Lines.Closed(Box(-31, -7, 31, 5)), 2, look.Ink, 1, 0.15f, 0);
        sheet.Ink([At(-30, -3.6f), At(30, -3.6f)], 1, look.Ink, 0.7f, 0.15f, 0);
        sheet.Fill(Lines.Soft(At(-4.5f, 5), At(-4.3f, -2), At(0, -5.5f), At(4.3f, -2), At(4.5f, 5)), look.Ink, 0.95f);
        return sheet.Bytes();
    }
}
