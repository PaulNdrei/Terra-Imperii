using Godot;
using Terra.Sim.Terrain;
using SimLand = Terra.Sim.Terrain.Land;

namespace Terra.Game.Land;

/// <summary>The pictures that the shaders of the land read. One pixel is one corner.</summary>
internal sealed class LandTextures
{
    private const int NoiseSize = 256;
    private readonly Relief _relief;

    public LandTextures(Relief relief)
    {
        _relief = relief;
        Ground = PaintGround();
        (Shape, Flow) = PaintWater();
        Noise = PaintNoise();
        Ripples = PaintRipples();
    }

    /// <summary>Red is sand, green is stone, blue is the distance to the water (1 is 16 metres) and alpha is the fertility.</summary>
    public ImageTexture Ground { get; }

    /// <summary>
    /// Red is the depth of the water in metres, negative on dry ground. Green is the height of the ground. Blue is 1 over a
    /// river and goes to 0 far from it, and the mist uses it. Alpha is the foam that a thing in the water makes.
    /// </summary>
    public ImageTexture Shape { get; }

    /// <summary>Red and green are the direction of the river, blue is the distance to the shore, alpha is 1 in a river.</summary>
    public ImageTexture Flow { get; }

    /// <summary>Four soft noises that repeat with no seam.</summary>
    public ImageTexture Noise { get; }

    public ImageTexture Ripples { get; }

    /// <summary>Tells all shaders the shape of the land and which area the pictures cover. The mist needs it on every thing.</summary>
    public void Share()
    {
        RenderingServer.GlobalShaderParameterSet("shape_map", Shape);
        RenderingServer.GlobalShaderParameterSet("mist_noise", Noise);
        RenderingServer.GlobalShaderParameterSet("map_origin", (-Relief.Border - 0.5f) * Relief.Cell);
        RenderingServer.GlobalShaderParameterSet("map_length", _relief.Size * Relief.Cell);
    }

    /// <summary>Gives a material the pictures.</summary>
    public void Give(ShaderMaterial material)
    {
        material.SetShaderParameter("ground_map", Ground);
        material.SetShaderParameter("flow_map", Flow);
        material.SetShaderParameter("noise_map", Noise);
        material.SetShaderParameter("ripple_map", Ripples);
    }

    private ImageTexture PaintGround()
    {
        var size = _relief.Size;
        var (sand, stone) = (new float[size * size], new float[size * size]);
        var (bank, fertile) = (new float[size * size], new float[size * size]);
        Parallel.For(0, size, row =>
        {
            for (var column = 0; column < size; column++)
            {
                var place = (row * size) + column;
                (sand[place], stone[place], fertile[place]) = GroundOf(column - Relief.Border, row - Relief.Border);
            }
        });
        var toWater = Distances.To(size, size, i => _relief.Depth((i % size) - Relief.Border, (i / size) - Relief.Border) > 0);
        for (var i = 0; i < bank.Length; i++)
        {
            bank[i] = Mathf.Min(toWater[i] / 16, 1);
        }
        Distances.Blur(sand, size, 1);
        Distances.Blur(stone, size, 1);
        Distances.Blur(fertile, size, 3);
        Distances.Blur(bank, size, 1);
        return Picture(Image.Format.Rgba8, Bytes(sand, stone, bank, fertile), size);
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
        var shape = new Half[size * size * 4];
        var wet = new bool[size * size];
        for (var i = 0; i < wet.Length; i++)
        {
            var (column, row) = ((i % size) - Relief.Border, (i / size) - Relief.Border);
            var depth = _relief.Depth(column, row);
            wet[i] = depth > 0;
            shape[i * 4] = (Half)depth;
            shape[(i * 4) + 1] = (Half)_relief.Height(column, row);
        }
        ContinueShore(shape, size);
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
        var toRiver = Distances.To(size, size, i => river[i] > 0.3f);
        for (var i = 0; i < wet.Length; i++)
        {
            shape[(i * 4) + 2] = (Half)Mathf.Exp(-toRiver[i] / 38);
            var flow = new Vector2(east[i], south[i]).Normalized();
            (east[i], south[i]) = ((flow.X * 0.5f) + 0.5f, (flow.Y * 0.5f) + 0.5f);
            shore[i] = Mathf.Min(shore[i] / 64, 1);
        }
        SoftenBed(shape, size, i => river[i] > 0.5f ? Mathf.SmoothStep(2, 7, shore[i] * 64) : 0);
        Distances.Blur(shore, size, 1);
        foreach (var stone in _relief.Stones)
        {
            Stir(shape, size, stone, i => new Vector2(east[i] - 0.5f, south[i] - 0.5f).Normalized());
        }
        var bytes = System.Runtime.InteropServices.MemoryMarshal.AsBytes(shape.AsSpan()).ToArray();
        return (Picture(Image.Format.Rgbah, bytes, size), Picture(Image.Format.Rgba8, Bytes(east, south, shore, river), size));
    }

    // The rules know the water only one corner behind the shore. The wet ground, the grass and the snow follow the depth,
    // so the slope must go on some metres. Without it, their edge shows the squares of the map.
    private static void ContinueShore(Half[] shape, int size)
    {
        const int reach = 6;
        var level = new Dictionary<int, float>();
        List<int> edge = [];
        for (var i = 0; i < size * size; i++)
        {
            if ((float)shape[i * 4] > Relief.Dry)
            {
                edge.Add(i);
            }
        }
        foreach (var i in edge)
        {
            level[i] = (float)shape[i * 4] + (float)shape[(i * 4) + 1];
        }
        for (var step = 0; step < reach; step++)
        {
            var next = new Dictionary<int, (float Sum, int Count)>();
            foreach (var i in edge)
            {
                foreach (var side in (ReadOnlySpan<int>)[-1, 1, -size, size])
                {
                    var place = i + side;
                    if (place >= 0 && place < size * size && !level.ContainsKey(place))
                    {
                        var (sum, count) = next.GetValueOrDefault(place);
                        next[place] = (sum + level[i], count + 1);
                    }
                }
            }
            edge = [.. next.Keys];
            foreach (var (place, (sum, count)) in next)
            {
                level[place] = sum / count;
                shape[place * 4] = (Half)Mathf.Clamp(level[place] - (float)shape[(place * 4) + 1], Relief.Dry, 0);
            }
        }
    }

    // A ford begins from one corner to the next, so clear water shows a straight step across the river. The mean of the
    // places around makes it soft. The bank keeps its own depth.
    private static void SoftenBed(Half[] shape, int size, Func<int, float> shareOf)
    {
        const int reach = 3;
        var soft = new List<(int Place, float Depth)>();
        for (var i = 0; i < size * size; i++)
        {
            var (column, row, share) = (i % size, i / size, shareOf(i));
            if (share <= 0 || column < reach || row < reach || column >= size - reach || row >= size - reach)
            {
                continue;
            }
            var (sum, count) = (0f, 0);
            for (var near = 0; near < ((2 * reach) + 1) * ((2 * reach) + 1); near++)
            {
                var place = i + (near % ((2 * reach) + 1)) - reach + (((near / ((2 * reach) + 1)) - reach) * size);
                if ((float)shape[place * 4] is > 0 and var depth)
                {
                    (sum, count) = (sum + depth, count + 1);
                }
            }
            soft.Add((i, Mathf.Lerp((float)shape[i * 4], sum / count, share)));
        }
        foreach (var (place, depth) in soft)
        {
            shape[place * 4] = (Half)depth;
        }
    }

    // The water breaks at a stone and in front of it. Behind the stone, the foam goes away along the river.
    private static void Stir(Half[] shape, int size, RiverStone stone, Func<int, Vector2> flowAt)
    {
        const int reach = 4;
        var at = new Vector2(stone.Place.X, stone.Place.Z) / Relief.Cell;
        var (column, row) = (Mathf.RoundToInt(at.X) + Relief.Border, Mathf.RoundToInt(at.Y) + Relief.Border);
        var flow = flowAt((row * size) + column);
        var wide = ((stone.Size * 0.8f) + 0.6f) / Relief.Cell;
        for (var r = Math.Max(row - reach, 0); r <= Math.Min(row + reach, size - 1); r++)
        {
            for (var c = Math.Max(column - reach, 0); c <= Math.Min(column + reach, size - 1); c++)
            {
                var to = new Vector2(c - Relief.Border, r - Relief.Border) - at;
                var (behind, beside) = (to.Dot(flow), to.Cross(flow));
                behind /= behind > 0 ? wide * 1.8f : wide;
                var foam = Mathf.Exp(-(behind * behind) - (beside * beside / (wide * wide)));
                var place = (((r * size) + c) * 4) + 3;
                shape[place] = (Half)Mathf.Max((float)shape[place], foam);
            }
        }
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
