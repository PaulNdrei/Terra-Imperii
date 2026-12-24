using System.Numerics;

namespace Terra.Play.Maps.Drawing;

/// <summary>Draws a <see cref="MapBorder"/> around the land.</summary>
internal static class BorderHand
{
    private const float Wide = 23;

    public static void Draw(MapHand hand)
    {
        var (sheet, border, unit) = (hand.Sheet, hand.Look.Border, hand.Frame.Unit);
        var (inner, wide) = (hand.Frame.Start, Wide * unit);
        var outer = inner - wide;
        var length = sheet.Side - (2 * outer);
        for (var side = 0; side < 4; side++)
        {
            // Along the band from its corner, and from its outer edge to the map. Each side is a turn of the first one.
            Vector2 At(float along, float deep)
            {
                var place = new Vector2(outer + along, outer + deep);
                for (var turn = 0; turn < side; turn++)
                {
                    place = new(sheet.Side - place.Y, place.X);
                }
                return place;
            }
            sheet.Fill([At(0, 0), At(length - wide, 0), At(length - wide, wide), At(0, wide)], border.Ground, border.Cover);
            var forms = Math.Max(1, (int)((length - (2 * wide)) / (wide * border.Step)));
            var step = (length - (2 * wide)) / forms;
            for (var i = 0; i < forms; i++)
            {
                Vector2[] Placed(Vector2[] form) => [.. form.Select(place => At(wide + ((i + place.X) * step), place.Y * wide))];
                foreach (var fill in border.Fills.Select(Placed))
                {
                    sheet.Fill(fill, border.Drawn, 0.9f);
                    if (border.Outline > 0)
                    {
                        sheet.Ink(fill, border.Outline, hand.Look.Ink, 0.8f, 0.12f, 0);
                    }
                }
                foreach (var line in border.Lines.Select(Placed))
                {
                    sheet.Ink(line, border.Pen, border.Drawn, 0.95f, 0.12f, 0);
                }
            }
            sheet.Fill([.. border.Corner.Select(place => At(place.X * wide, place.Y * wide))], border.Drawn, 0.95f);
            sheet.Ink([At(0, 0), At(length, 0)], 2, hand.Look.Ink, 0.95f, 0.45f, 0);
            sheet.Ink([At(wide, wide), At(length - wide, wide)], 2.4f, hand.Look.Ink, 0.95f, 0.45f, 0);
        }
    }
}
