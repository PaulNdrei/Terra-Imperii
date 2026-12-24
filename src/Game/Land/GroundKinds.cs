using Godot;
using Terra.Play.Maps;
using Terra.Sim.Terrain;
using SimLand = Terra.Sim.Terrain.Land;

namespace Terra.Game.Land;

/// <summary>What the ground is at one place. All values go from 0 to 1.</summary>
/// <param name="Green">How much water the grass has: dry at 0 and lush at 1.</param>
/// <param name="Bare">Dry earth with no plants.</param>
/// <param name="High">High grass. At 0 the grass is short.</param>
/// <param name="Gravel">Stones on a hill.</param>
/// <param name="Light">Dark in a valley and light on a ridge, so that the eye finds them from far. Flat ground has 0.5.</param>
internal readonly record struct GroundKind(float Green, float Bare, float High, float Gravel, float Light);

/// <summary>What decides the kind of the ground at one place. The noises go from 0 to 1.</summary>
/// <param name="Growth">How well the grass grows: the water and the slope of the rules, and the thirst of the place.</param>
/// <param name="Slope">0 is flat, and 0.3 is very steep.</param>
/// <param name="Hollow">Metres below the land around it. It is negative on a ridge.</param>
/// <param name="Valley">The same for the land in a wide circle.</param>
/// <param name="Stony">The stones of this place of the Earth. 1 is usual.</param>
/// <param name="Wide">Soft noise with large shapes, for the water in the ground.</param>
/// <param name="Stand">Soft noise for the stands of high grass.</param>
/// <param name="Rough">Soft noise for the earth and the stones.</param>
internal readonly record struct Spot(float Growth, float Slope, float Hollow, float Valley, float Stony, float Wide, float Stand, float Rough);

/// <summary>
/// The kinds of the ground for each corner of the land. They flow into each other: water runs into a hollow, so it is green,
/// and the wind and the rain leave a ridge dry and stony. The picture on the card and the small plants both read it. The
/// lists have bytes, from 0 to 255, because they stay for the whole game.
/// </summary>
internal sealed class GroundKinds
{
    // The two circles that say if a place is a hollow or a ridge, in corners.
    private const int Near = 6;
    private const int Far = 24;

    // The relief outside the map repeats the heights of the edge, so each bump there becomes a long ridge. The shape and
    // the water of the map fade over this many corners, else the ground has long stripes and shows the edge.
    private const int FadeOutside = 60;

    public GroundKinds(Relief relief, LandCharacter look)
    {
        var size = relief.Size;
        var (green, bare, high, gravel, light) = (new float[size * size], new float[size * size], new float[size * size], new float[size * size], new float[size * size]);
        var (near, far) = (new float[size * size], new float[size * size]);
        Parallel.For(0, size, row =>
        {
            for (var column = 0; column < size; column++)
            {
                // The bed of the sea is no valley.
                near[(row * size) + column] = Mathf.Max(relief.Height(column - Relief.Border, row - Relief.Border), 0);
            }
        });
        near.CopyTo(far, 0);
        Distances.Blur(near, size, Near);
        Distances.Blur(far, size, Far);
        // The shapes are soft, so each second corner is enough, and a new city starts sooner. The others take the middle.
        Parallel.For(0, (size + 1) / 2, line =>
        {
            for (var i = line * 2 * size; i < ((line * 2) + 1) * size; i += 2)
            {
                var (column, row) = ((i % size) - Relief.Border, (line * 2) - Relief.Border);
                var (x, z) = (column * Relief.Cell, row * Relief.Cell);
                var height = Mathf.Max(relief.Height(column, row), 0);
                var known = 1 - Mathf.SmoothStep(0, FadeOutside, Outside(relief, column, row));
                var kind = Of(new(
                    look.Growth(Fertile(relief, column, row)),
                    (1 - relief.Normal(column, row).Y) * known,
                    (near[i] - height) * known,
                    (far[i] - height) * known,
                    look.Stony,
                    SoftNoise.Rough(x / 125, z / 125, 230),
                    SoftNoise.Rough(x / 44, z / 44, 233),
                    SoftNoise.Rough(x / 62, z / 62, 236)));
                (green[i], bare[i], high[i], gravel[i], light[i]) = (kind.Green, kind.Bare, kind.High, kind.Gravel, kind.Light);
            }
        });
        foreach (var values in (float[][])[green, bare, high, gravel, light])
        {
            FillBetween(values, size);
        }

        // The slope can change at each corner, and the rules give no growth to sand and stone. The kinds still flow into
        // each other.
        Distances.Blur(green, size, 2);
        foreach (var values in (float[][])[bare, high, gravel])
        {
            Distances.Blur(values, size, 1);
        }
        (Green, Bare, High, Gravel, Light) = (LandTextures.Bytes(green), LandTextures.Bytes(bare), LandTextures.Bytes(high), LandTextures.Bytes(gravel), LandTextures.Bytes(light));
    }

    // First the missing corners of each second row, and then the missing rows.
    internal static void FillBetween(float[] values, int size)
    {
        Parallel.For(0, (size + 1) / 2, line =>
        {
            for (var i = line * 2 * size; i < ((line * 2) + 1) * size; i += 2)
            {
                var hasNext = (i % size) + 2 < size;
                if ((i % size) + 1 < size)
                {
                    values[i + 1] = hasNext ? (values[i] + values[i + 2]) / 2 : values[i];
                }
            }
        });
        Parallel.For(0, size / 2, line =>
        {
            for (var i = ((line * 2) + 1) * size; i < ((line * 2) + 2) * size; i++)
            {
                values[i] = i + size < values.Length ? (values[i - size] + values[i + size]) / 2 : values[i - size];
            }
        });
    }

    public byte[] Green { get; }

    public byte[] Bare { get; }

    public byte[] High { get; }

    public byte[] Gravel { get; }

    public byte[] Light { get; }

    public static GroundKind Of(Spot spot)
    {
        var hollow = Mathf.Clamp((spot.Hollow / 1.6f) + (spot.Valley / 7), -1, 1);
        var green = (spot.Growth * 0.72f) + ((spot.Wide - 0.5f) * 1.1f) + 0.10f + (hollow * (hollow > 0 ? 0.18f : 0.08f)) - (spot.Slope * 0.5f);
        green = Mathf.Clamp(green, 0, 1);
        var dry = 1 - Mathf.SmoothStep(0.30f, 0.62f, green);
        var ridge = Mathf.SmoothStep(0.15f, 0.9f, -hollow) * (0.4f + spot.Rough);
        var steep = Mathf.SmoothStep(0.03f, 0.13f, spot.Slope);
        var bare = Mathf.SmoothStep(0.56f, 0.86f, spot.Rough + (steep * 0.18f) + (ridge * 0.07f) - ((1 - dry) * 0.26f));
        var gravel = Mathf.SmoothStep(0.24f, 0.72f, ((steep * 0.50f) + (ridge * 0.20f)) * spot.Stony * (0.45f + spot.Rough));
        var high = Mathf.SmoothStep(0.50f, 0.66f, spot.Stand + (hollow * 0.10f)) * (1 - (bare * 0.9f)) * (1 - gravel);
        // A bright top on each hill looks like sand, so the valleys do most of the work. A small mound gets only a little of
        // it, else it is a pale disc from far.
        var light = 0.5f - Mathf.Clamp((spot.Hollow / 20) + (spot.Valley / 26), -0.20f, 0.5f);
        return new(green, bare, high, gravel, light);
    }

    // The rules end at the edge of the map. Past it, the grass goes softly to a noise.
    private static float Fertile(Relief relief, int column, int row)
    {
        var land = relief.Land;
        var edge = land.FertilityAt(column * SimLand.CellSize, row * SimLand.CellSize) / 100f;
        var away = Outside(relief, column, row);
        return away == 0 ? edge : Mathf.Lerp(edge, SoftNoise.Rough(column / 90f, row / 90f, 90), Mathf.SmoothStep(0, FadeOutside, away));
    }

    // The corners between this one and the edge of the map. It is 0 inside.
    private static int Outside(Relief relief, int column, int row) =>
        Math.Max(0, Math.Max(Math.Max(-column, column - relief.Land.Columns), Math.Max(-row, row - relief.Land.Rows)));
}
