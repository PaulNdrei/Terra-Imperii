using Terra.Sim.Core;
using Terra.Sim.Terrain;

namespace Terra.Play.Maps;

/// <summary>
/// Paints the whole land of a world from above, north up, in the colors of the game. The page of a new game shows it. It
/// reads the real land, so a picture never promises a coast that the player does not get.
/// </summary>
public static class LandPainter
{
    // The colors of terrain.gdshader and water.gdshader, with the light of the day in them.
    private static readonly Tint Lush = new(116, 160, 62);
    private static readonly Tint Meadow = new(163, 183, 84);
    private static readonly Tint Dry = new(210, 189, 108);
    private static readonly Tint High = new(190, 158, 104);
    private static readonly Tint Rock = new(186, 174, 156);
    private static readonly Tint Sand = new(238, 212, 156);
    private static readonly Tint Leaves = new(78, 116, 46);
    private static readonly Tint Needles = new(58, 98, 58);
    private static readonly Tint Shallow = new(104, 198, 190);
    private static readonly Tint Turquoise = new(38, 152, 172);
    private static readonly Tint Deep = new(20, 92, 142);
    private static readonly Tint River = new(48, 138, 160);
    private static readonly Tint Crossing = new(246, 226, 176);
    private static readonly Tint Roof = new(188, 76, 44);
    private static readonly Tint Marble = new(250, 244, 230);

    /// <summary>The picture as rows of red, green and blue bytes, from the north-west corner.</summary>
    /// <param name="world">A world with its land and its trees.</param>
    /// <param name="side">The pixels on each side.</param>
    public static byte[] Paint(World world, int side)
    {
        var land = world.All<Land>()[0].Component;
        var picture = new Tint[side * side];
        for (var row = 0; row < side; row++)
        {
            for (var column = 0; column < side; column++)
            {
                picture[(row * side) + column] = Blend(land, column, row, side);
            }
        }
        Trees(world, land, picture, side);
        RiverLine(land, picture, side);
        Crossings(land, picture, side);
        Village(land, picture, side);
        var bytes = new byte[picture.Length * 3];
        for (var i = 0; i < picture.Length; i++)
        {
            (bytes[3 * i], bytes[(3 * i) + 1], bytes[(3 * i) + 2]) = (picture[i].Red, picture[i].Green, picture[i].Blue);
        }
        return bytes;
    }

    // The mean of some points, so that the coast has a soft edge.
    private static Tint Blend(Land land, int column, int row, int side)
    {
        const int points = 3;
        double red = 0, green = 0, blue = 0;
        for (var i = 0; i < points * points; i++)
        {
            var c = (int)((column + (((i % points) + 0.5) / points)) * land.Columns / side);
            var r = (int)((row + (((i / points) + 0.5) / points)) * land.Rows / side);
            var paint = At(land, c, r);
            (red, green, blue) = (red + paint.Red, green + paint.Green, blue + paint.Blue);
        }
        const double all = points * points;
        return new((byte)(red / all), (byte)(green / all), (byte)(blue / all));
    }

    private static Tint At(Land land, int c, int r)
    {
        var (x, z) = (c * Land.CellSize, r * Land.CellSize);
        var height = land.CornerHeight(c, r) / 1000.0;
        var ground = land.GroundAt(x, z);
        if (ground == Ground.Sea)
        {
            return height > -4 ? Tint.Mix(Shallow, Turquoise, -height / 4) : Tint.Mix(Turquoise, Deep, (-height - 4) / 8);
        }
        // Like the green of the game: near fresh water and on flat ground.
        var green = land.FertilityAt(x, z) / 100.0;
        var paint = green > 0.5 ? Tint.Mix(Meadow, Lush, (green - 0.5) * 2) : Tint.Mix(Dry, Meadow, green * 2);
        paint = Tint.Mix(paint, High, (height - 22) / 40);
        paint = ground switch
        {
            Ground.Sand => Sand,
            Ground.Stone => Rock,
            _ => paint,
        };
        // The sun is in the north-west, as on each map of paper.
        var (west, east) = (land.CornerHeight(Math.Max(c - 2, 0), r), land.CornerHeight(Math.Min(c + 2, land.Columns), r));
        var (north, south) = (land.CornerHeight(c, Math.Max(r - 2, 0)), land.CornerHeight(c, Math.Min(r + 2, land.Rows)));
        var light = (east - west + south - north) / (4.0 * Land.CellSize);
        return paint.Lit(1 + Math.Clamp(light * 1.1, -0.38, 0.22));
    }

    private static void Trees(World world, Land land, Tint[] picture, int side)
    {
        var width = land.Columns * Land.CellSize / side;
        var crowded = new int[picture.Length];
        var pines = new int[picture.Length];
        foreach (var (entity, tree) in world.All<Tree>())
        {
            var place = Pixel(land, world.Get<Position>(entity), side);
            crowded[place]++;
            pines[place] += tree.Kind == TreeKind.Pine ? 1 : 0;
        }
        // The trees that a pixel can hold, when the forest is thick: one for each 4 metres.
        var full = Math.Max(0.5, land.Columns * land.Rows / 4.0 / picture.Length * 0.6);
        for (var i = 0; i < picture.Length; i++)
        {
            // With the pixels around it, a wood is one shape and not many dots.
            var (near, dark, count) = (0, 0, 0);
            for (var row = Math.Max(0, (i / side) - 1); row <= Math.Min(side - 1, (i / side) + 1); row++)
            {
                for (var column = Math.Max(0, (i % side) - 1); column <= Math.Min(side - 1, (i % side) + 1); column++)
                {
                    near += crowded[(row * side) + column];
                    dark += pines[(row * side) + column];
                    count++;
                }
            }
            if (near > 0 && land.GroundAt((i % side * width) + (width / 2), (i / side * width) + (width / 2)) == Ground.Grass)
            {
                picture[i] = Tint.Mix(picture[i], Tint.Mix(Leaves, Needles, (double)dark / near), Math.Min(1, near / full / count) * 0.8);
            }
        }
    }

    // A river of ten metres is thinner than a pixel, so it gets a line that a person can see.
    private static void RiverLine(Land land, Tint[] picture, int side)
    {
        for (var r = 0; r <= land.Rows; r++)
        {
            for (var c = 0; c <= land.Columns; c++)
            {
                var at = new Position(c * Land.CellSize, r * Land.CellSize);
                if (land.GroundAt(at.X, at.Z) == Ground.River)
                {
                    picture[Pixel(land, at, side)] = River;
                }
            }
        }
    }

    // A short bright line over the river, as on a map of paper. It is longer than a true ford, so that a person sees it.
    private static void Crossings(Land land, Tint[] picture, int side)
    {
        var scale = side * 1000f / (land.Columns * Land.CellSize);
        var (half, wide) = (side / 80f, side / 260f);
        foreach (var ford in Fords.Of(land))
        {
            var middle = ford.Middle * scale;
            for (var row = Math.Max(0, (int)(middle.Y - half - 2)); row <= Math.Min(side - 1, (int)(middle.Y + half + 2)); row++)
            {
                for (var column = Math.Max(0, (int)(middle.X - half - 2)); column <= Math.Min(side - 1, (int)(middle.X + half + 2)); column++)
                {
                    var at = (ford with { Middle = middle }).From(new(column + 0.5f, row + 0.5f));
                    var away = MathF.Max(MathF.Abs(at.X) - half, MathF.Abs(at.Y) - wide);
                    var place = (row * side) + column;
                    picture[place] = Tint.Mix(Crossing, picture[place], away + 0.5f);
                }
            }
        }
    }

    // A red mark with a bright edge shows where the first huts stand.
    private static void Village(Land land, Tint[] picture, int side)
    {
        var middle = Pixel(land, land.Start, side);
        var (column, row) = (middle % side, middle / side);
        var size = side / 60.0;
        for (var i = 0; i < picture.Length; i++)
        {
            var (across, down) = ((i % side) - column, (i / side) - row);
            var away = Math.Sqrt((across * across) + (down * down)) - size;
            if (away < size)
            {
                picture[i] = Tint.Mix(Tint.Mix(Roof, Marble, away + 0.5), picture[i], away - (size * 0.6) + 0.5);
            }
        }
    }

    private static int Pixel(Land land, Position at, int side)
    {
        var column = Math.Clamp((int)((long)at.X * side / (land.Columns * Land.CellSize)), 0, side - 1);
        var row = Math.Clamp((int)((long)at.Z * side / (land.Rows * Land.CellSize)), 0, side - 1);
        return (row * side) + column;
    }
}
