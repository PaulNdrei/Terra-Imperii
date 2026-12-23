using Godot;
using Terra.Sim.Terrain;
using SimLand = Terra.Sim.Terrain.Land;

namespace Terra.Game.Land;

/// <summary>The pictures that the shaders of the land read. One pixel is one corner.</summary>
internal sealed class LandTextures
{
    private const int NoiseSize = 256;
    private readonly Relief _relief;

    public LandTextures(Relief relief, IReadOnlyList<PlantedTree> trees)
    {
        _relief = relief;
        (Ground, Forest) = PaintGround(trees);
        (Shape, Flow) = PaintWater();
        Noise = PaintNoise();
        Ripples = PaintRipples();
    }

    /// <summary>Red is sand, green is stone, blue is the forest and alpha is the fertility.</summary>
    public ImageTexture Ground { get; }

    /// <summary>The share of the ground under trees, for each corner.</summary>
    public float[] Forest { get; }

    /// <summary>Red is the depth of the water in metres, negative on dry ground. Green is the height of the ground.</summary>
    public ImageTexture Shape { get; }

    /// <summary>Red and green are the direction of the river, blue is the distance to the shore, alpha is 1 in a river.</summary>
    public ImageTexture Flow { get; }

    /// <summary>Four soft noises that repeat with no seam.</summary>
    public ImageTexture Noise { get; }

    public ImageTexture Ripples { get; }

    /// <summary>Gives a material the pictures, and tells it which area they cover.</summary>
    public void Give(ShaderMaterial material)
    {
        material.SetShaderParameter("ground_map", Ground);
        material.SetShaderParameter("shape_map", Shape);
        material.SetShaderParameter("flow_map", Flow);
        material.SetShaderParameter("noise_map", Noise);
        material.SetShaderParameter("ripple_map", Ripples);
        material.SetShaderParameter("map_origin", (-Relief.Border - 0.5f) * Relief.Cell);
        material.SetShaderParameter("map_length", _relief.Size * Relief.Cell);
    }

    private (ImageTexture Picture, float[] Forest) PaintGround(IReadOnlyList<PlantedTree> trees)
    {
        var size = _relief.Size;
        var (sand, stone) = (new float[size * size], new float[size * size]);
        var (forest, fertile) = (new float[size * size], new float[size * size]);
        Parallel.For(0, size, row =>
        {
            for (var column = 0; column < size; column++)
            {
                var place = (row * size) + column;
                (sand[place], stone[place], fertile[place]) = GroundOf(column - Relief.Border, row - Relief.Border);
            }
        });
        foreach (var tree in trees)
        {
            var column = Mathf.RoundToInt(tree.X / Relief.Cell) + Relief.Border;
            var row = Mathf.RoundToInt(tree.Z / Relief.Cell) + Relief.Border;
            if (column >= 0 && row >= 0 && column < size && row < size)
            {
                forest[(row * size) + column] += 4.2f;
            }
        }
        Distances.Blur(sand, size, 1);
        Distances.Blur(stone, size, 1);
        Distances.Blur(fertile, size, 3);
        Distances.Blur(forest, size, 2);
        return (Picture(Image.Format.Rgba8, Bytes(sand, stone, forest, fertile), size), forest);
    }

    private (float Sand, float Stone, float Fertile) GroundOf(int column, int row)
    {
        var land = _relief.Land;
        var (x, z) = (column * SimLand.CellSize, row * SimLand.CellSize);
        var edge = land.FertilityAt(x, z) / 100f;
        if (column >= 0 && row >= 0 && column <= land.Columns && row <= land.Rows)
        {
            var ground = land.GroundAt(x, z);
            return (ground is Terra.Sim.Terrain.Ground.Sand or Terra.Sim.Terrain.Ground.Sea ? 1 : 0, ground == Terra.Sim.Terrain.Ground.Stone ? 1 : 0, edge);
        }
        var out1 = Math.Max(Math.Max(-column, column - land.Columns), Math.Max(-row, row - land.Rows));
        var wild = SoftNoise.Rough(column / 90f, row / 90f, 90);
        var height = _relief.Height(column, row);
        return (1 - Mathf.SmoothStep(1.2f, 1.9f, height), 0, Mathf.Lerp(edge, wild, Mathf.SmoothStep(0, 60, out1)));
    }

    private (ImageTexture Shape, ImageTexture Flow) PaintWater()
    {
        var size = _relief.Size;
        var shape = new Half[size * size * 2];
        var wet = new bool[size * size];
        for (var i = 0; i < wet.Length; i++)
        {
            var (column, row) = ((i % size) - Relief.Border, (i / size) - Relief.Border);
            var depth = _relief.Depth(column, row);
            wet[i] = depth > 0;
            shape[i * 2] = (Half)depth;
            shape[(i * 2) + 1] = (Half)_relief.Height(column, row);
        }
        var shore = Distances.To(size, size, i => !wet[i]);

        // A river is never as wide as the sea, so its flow goes to the nearest wide water.
        var along = Distances.Along(size, i => shore[i] > 16, wet);
        var (east, south, river) = (new float[wet.Length], new float[wet.Length], new float[wet.Length]);
        for (var i = 0; i < wet.Length; i++)
        {
            if (along[i] is 0 or Distances.Unreached)
            {
                continue;
            }
            river[i] = Mathf.SmoothStep(8, 24, along[i]);
            float Slope(int step) =>
                i - step < 0 || i + step >= wet.Length || along[i - step] == Distances.Unreached || along[i + step] == Distances.Unreached
                    ? 0
                    : along[i - step] - along[i + step];
            (east[i], south[i]) = (Slope(1), Slope(size));
        }
        Distances.Blur(east, size, 3);
        Distances.Blur(south, size, 3);
        Distances.Blur(river, size, 1);
        for (var i = 0; i < wet.Length; i++)
        {
            var flow = new Vector2(east[i], south[i]).Normalized();
            (east[i], south[i]) = ((flow.X * 0.5f) + 0.5f, (flow.Y * 0.5f) + 0.5f);
            shore[i] = Mathf.Min(shore[i] / 64, 1);
        }
        Distances.Blur(shore, size, 1);
        var bytes = System.Runtime.InteropServices.MemoryMarshal.AsBytes(shape.AsSpan()).ToArray();
        return (Picture(Image.Format.Rgh, bytes, size), Picture(Image.Format.Rgba8, Bytes(east, south, shore, river), size));
    }

    private static ImageTexture PaintNoise()
    {
        var channels = new float[4][];
        for (var i = 0; i < 4; i++)
        {
            using var noise = new FastNoiseLite { Seed = 31 + i, Frequency = 0.022f + (i * 0.009f), FractalOctaves = 3 };
            using var image = noise.GetSeamlessImage(NoiseSize, NoiseSize);
            image.Convert(Image.Format.L8);
            channels[i] = [.. image.GetData().Select(value => value / 255f)];
        }
        return Picture(Image.Format.Rgba8, Bytes(channels[0], channels[1], channels[2], channels[3]), NoiseSize, true);
    }

    private static ImageTexture PaintRipples()
    {
        using var noise = new FastNoiseLite { Seed = 9, Frequency = 0.02f, FractalOctaves = 3, NoiseType = FastNoiseLite.NoiseTypeEnum.SimplexSmooth };
        var image = noise.GetSeamlessImage(NoiseSize, NoiseSize);
        image.Convert(Image.Format.Rgba8);
        image.BumpMapToNormalMap(9);
        image.GenerateMipmaps();
        return ImageTexture.CreateFromImage(image);
    }

    private static byte[] Bytes(float[] red, float[] green, float[] blue, float[] alpha)
    {
        var bytes = new byte[red.Length * 4];
        static byte Byte(float value) => (byte)Mathf.Clamp((value * 255) + 0.5f, 0, 255);
        for (var i = 0; i < red.Length; i++)
        {
            (bytes[i * 4], bytes[(i * 4) + 1]) = (Byte(red[i]), Byte(green[i]));
            (bytes[(i * 4) + 2], bytes[(i * 4) + 3]) = (Byte(blue[i]), Byte(alpha[i]));
        }
        return bytes;
    }

    private static ImageTexture Picture(Image.Format format, byte[] bytes, int size, bool small = false)
    {
        var image = Image.CreateFromData(size, size, false, format, bytes);
        if (small)
        {
            image.GenerateMipmaps();
        }
        return ImageTexture.CreateFromImage(image);
    }
}
