using System.Numerics;

namespace Terra.Play.Maps.Drawing;

/// <summary>The coast, the lines of the sea, the rivers and the beaches.</summary>
internal static class WaterHand
{
    public static void Draw(MapHand hand)
    {
        Sea(hand);
        foreach (var line in Fields.Contours(hand.Chart.Dry, 0.5f))
        {
            hand.Sheet.Ink(hand.On(line), hand.Frame.IsSmall ? 2.1f : 3.1f, hand.Look.Ink, 0.95f, 0.7f, 0.004f);
        }
        Rivers(hand);
        if (!hand.Frame.IsSmall)
        {
            Beach(hand);
        }
    }

    private static void Sea(MapHand hand)
    {
        var (look, frame) = (hand.Look, hand.Frame);
        foreach (var line in frame.IsSmall ? look.WaterLines.Take(1) : look.WaterLines)
        {
            foreach (var contour in Fields.Contours(hand.Chart.Offshore, line.Away * frame.Pen / frame.Cell))
            {
                foreach (var piece in Pieces(hand, hand.On(contour), frame.IsSmall ? null : line.Lift))
                {
                    hand.Sheet.Ink(piece, line.Width * (frame.IsSmall ? 0.75f : 1), look.Water, line.Cover, 0.6f, line.Lift is null ? 0.02f : 0.12f);
                }
            }
        }
        if (frame.IsSmall || look.Waves <= 0)
        {
            return;
        }

        // Rows of small waves. They leave room for the lines of the coast.
        const float across = 46, down = 21, room = 34;
        for (var row = 0; row * down * frame.Unit < frame.End - frame.Start; row++)
        {
            for (var column = 0; column * across * frame.Unit < frame.End - frame.Start; column++)
            {
                var place = new Vector2(((column + (row % 2 / 2f)) * across) + 6 + hand.Dice.Between(-4, 4), (row * down) + 14 + hand.Dice.Between(-3, 3));
                var middle = new Vector2(frame.Start) + (place * frame.Unit);
                if (hand.At(hand.Chart.Dry, middle) < 0.02f && hand.Away(hand.Chart.Offshore, middle) > room)
                {
                    Wave(hand, middle, hand.Dice.Between(8, 11));
                }
            }
        }
    }

    // The parts between two lifts of the pen.
    private static IEnumerable<List<Vector2>> Pieces(MapHand hand, List<Vector2> line, float? lift)
    {
        if (lift is not { } often)
        {
            yield return line;
            yield break;
        }
        for (var from = 0; from < line.Count;)
        {
            var to = Math.Min(line.Count, from + (int)(hand.Dice.Between(60, 170) * (1 - (0.55f * often))));
            yield return line[from..to];
            from = to + (int)hand.Dice.Between(2, 4 + (12 * often));
        }
    }

    private static void Wave(MapHand hand, Vector2 middle, float half)
    {
        Vector2 At(float x, float y) => middle + (new Vector2(x * half, y) * hand.Frame.Unit);
        hand.Sheet.Ink(Lines.Soft(At(-1, 0), At(-0.5f, -3.4f), middle, At(0.5f, -3.4f), At(1, 0)), 1.5f, hand.Look.Water, hand.Look.Waves, 0.3f, 0.35f);
    }

    // In pixels. A river grows toward the sea, and its source is only a thin line.
    private static float HalfWidth(MapHand hand, RiverTrace river, float share)
    {
        const float young = 0.25f, mouth = 0.93f;
        var grown = hand.Frame.IsSmall ? 6.5f + (5 * share) : 3.2f + (6.5f * share) + (river.JoinsAnother ? 0 : MathF.Max(0, share - mouth) * 60);
        float Thin(float way) => float.Lerp(0.12f, 1, MathF.Min(1, way / young));
        return grown * hand.Frame.Unit * (river.HasSource ? Thin(share) : 1) * (river.HasMouth ? 1 : Thin(1 - share));
    }

    private static void Rivers(MapHand hand)
    {
        List<(List<Vector2> Line, List<Vector2> Left, List<Vector2> Right)> rivers = [.. hand.Chart.Rivers.Select(river => Sides(hand, river))];
        foreach (var (_, left, right) in rivers)
        {
            Water(hand, left, right);
            Banks(hand, left, right);
        }

        // Where two arms meet, no bank may cross the water of the other one.
        foreach (var (line, left, right) in rivers.Skip(rivers.Count > 1 ? 0 : 1))
        {
            const float inside = 0.75f;
            List<Vector2> Nearer(List<Vector2> bank) => [.. bank.Zip(line, (side, middle) => Vector2.Lerp(middle, side, inside))];
            Water(hand, Nearer(left), Nearer(right));
        }
        rivers.ForEach(river => Flow(hand, river.Line));
        foreach (var (middle, across) in hand.Chart.Crossings)
        {
            Crossing(hand, hand.Frame.On(middle), across);
        }
    }

    // The middle of the water and both banks, with a point of each at each step.
    private static (List<Vector2> Line, List<Vector2> Left, List<Vector2> Right) Sides(MapHand hand, RiverTrace river)
    {
        var unit = hand.Frame.Unit;
        var line = Lines.Even(hand.On(river.Line), 4 * unit * (hand.Frame.IsSmall ? 2 : 1));
        List<Vector2> left = [], right = [];
        for (var i = 0; i < line.Count; i++)
        {
            var way = Vector2.Normalize(line[Math.Min(line.Count - 1, i + 2)] - line[Math.Max(0, i - 2)]);
            var half = HalfWidth(hand, river, i / (line.Count - 1f)) * (1 + (0.12f * SoftNoise.At(i * 0.15f, 1, 61)));
            var middle = line[i] + (new Vector2(SoftNoise.At(i * 0.12f, 2, 62), SoftNoise.At(i * 0.12f, 3, 63)) * 1.5f * unit);
            left.Add(middle + (new Vector2(-way.Y, way.X) * half));
            right.Add(middle - (new Vector2(-way.Y, way.X) * half));
        }
        return (line, left, right);
    }

    // At the mouth, the water covers the line of the coast, takes the color of the sea and ends in it.
    private static void Water(MapHand hand, List<Vector2> left, List<Vector2> right) =>
        hand.Sheet.Fill([.. left, .. Enumerable.Reverse(right)], pixel =>
        {
            var dry = hand.At(hand.Chart.Dry, pixel);
            return (Vector3.Lerp(hand.Look.SeaNear, hand.Look.River, Math.Clamp((dry - 0.5f) * 2, 0, 1)), Math.Clamp((dry - 0.08f) * 5, 0, 1));
        });

    private static void Banks(MapHand hand, List<Vector2> left, List<Vector2> right)
    {
        // A river can come to the coast from the side, so each bank ends at its own place.
        foreach (var bank in (List<Vector2>[])[left, right])
        {
            hand.Sheet.Ink(bank[..DryPart(hand, bank)], hand.Frame.IsSmall ? 1.1f : 1.8f, hand.Look.Ink, 0.9f, 0.2f, 0.02f);
        }
    }

    private static int DryPart(MapHand hand, List<Vector2> line) => line.FindLastIndex(place => hand.At(hand.Chart.Dry, place) >= 0.5f) + 1;

    // A bright way over the river, with stones to step on. It is longer than a true ford, so that a person sees it.
    private static void Crossing(MapHand hand, Vector2 middle, Vector2 across)
    {
        const float half = 15, wide = 4.6f;
        var unit = hand.Frame.Unit * (hand.Frame.IsSmall ? 1.5f : 1);
        var along = new Vector2(-across.Y, across.X);
        Vector2 At(float x, float y) => middle + (((across * x) + (along * y)) * unit);
        hand.Sheet.Fill([At(-half, -wide), At(half, -wide), At(half, wide), At(-half, wide)], hand.Look.Paper, 0.96f);
        if (hand.Frame.IsSmall)
        {
            return;
        }
        foreach (var side in (float[])[-wide, wide])
        {
            hand.Sheet.Ink(Lines.Even([At(-half, side), At(half, side)], 3 * unit), 1.3f, hand.Look.Ink, 0.85f, 0.2f, 0.1f);
        }
        for (var step = -2; step <= 2; step++)
        {
            hand.Sheet.Fill(Lines.Circle(At(step * 5.4f, hand.Dice.Between(-1, 1)), hand.Dice.Between(1.5f, 1.9f) * unit, 10), hand.Look.Ink, 0.75f);
        }
    }

    // Some small lines in the middle of the water.
    private static void Flow(MapHand hand, List<Vector2> line)
    {
        for (var i = line.Count / 3; !hand.Frame.IsSmall && i < DryPart(hand, line) - 14; i += (int)hand.Dice.Between(13, 26))
        {
            hand.Sheet.Ink(line[i..(i + 8)], 0.9f, hand.Look.Water, 0.7f, 0.3f, 0.4f);
        }
    }

    private static void Beach(MapHand hand)
    {
        const int grains = 9_000;
        for (var i = 0; i < grains; i++)
        {
            var place = hand.Anywhere();
            if (hand.At(hand.Chart.Dry, place) > 0.5f && hand.At(hand.Chart.Sand, place) > 0.35f && hand.Away(hand.Chart.Inland, place) > 4 && hand.Away(hand.Chart.FromRiver, place) > 14)
            {
                hand.Sheet.Fill(Lines.Circle(place, hand.Dice.Between(0.7f, 1.15f) * hand.Frame.Unit, 6), hand.Look.Ink, 0.6f);
            }
        }
    }
}
