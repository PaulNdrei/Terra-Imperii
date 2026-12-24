using System.Numerics;

namespace Terra.Play.Maps.Drawing;

/// <summary>
/// The sheet that the hand draws on. Each color gets the grain of its place, so the paper shows through all paint. It begins
/// with no color at all: a sheet can be a map, or a small mark to lay on a map.
/// </summary>
/// <param name="side">The pixels on each side.</param>
/// <param name="unit">The pixels of one unit of the pen. All lengths of a line count in it.</param>
internal sealed class Sheet(int side, float unit)
{
    private readonly Vector3[] _colors = new Vector3[side * side];
    private readonly float[] _solid = new float[side * side];
    private readonly float[] _cover = new float[side * side];
    private int _lines;

    public int Side { get; } = side;

    /// <summary>The paper of each pixel, near 1.</summary>
    public float[] Grain { get; } = [.. Enumerable.Repeat(1f, side * side)];

    /// <summary>The pen draws only from here to <see cref="To"/>.</summary>
    public int From { get; private set; }

    public int To { get; private set; } = side;

    public void Keep(int from, int to) => (From, To) = (from, to);

    /// <summary>Lays a color on a pixel.</summary>
    public void Lay(int at, Vector3 color, float cover)
    {
        if (cover <= 0)
        {
            return;
        }
        cover = Math.Min(cover, 1);
        var under = _solid[at] * (1 - cover);
        var solid = cover + under;
        _colors[at] = ((color * Grain[at] * cover) + (_colors[at] * under)) / solid;
        _solid[at] = solid;
    }

    /// <summary>Makes a pixel darker.</summary>
    public void Wear(int at, Vector3 light) => _colors[at] *= light;

    /// <summary>Leaves only a part of a pixel. A shadow lies on the rest.</summary>
    public void Cut(int at, float left, Vector3 shadow, float cover)
    {
        var solid = left + ((1 - left) * cover);
        if (solid > 0)
        {
            _colors[at] = ((_colors[at] * left) + (shadow * (1 - left) * cover)) / solid;
        }
        _solid[at] *= solid;
    }

    /// <summary>A line of ink.</summary>
    /// <param name="path">The places that the hand wants to pass.</param>
    /// <param name="width">The units of its width.</param>
    /// <param name="color">The ink.</param>
    /// <param name="cover">How much of the paper it covers, from 0 to 1.</param>
    /// <param name="shake">How far the hand strays, in units.</param>
    /// <param name="taper">The share of the line that gets thin, at each end.</param>
    /// <param name="press">Makes the line wider or thinner at a share of the way.</param>
    public void Ink(IReadOnlyList<Vector2> path, float width, Vector3 color, float cover = 1, float shake = 0.6f, float taper = 0.2f, Func<float, float>? press = null)
    {
        if (path.Count < 2)
        {
            return;
        }
        var step = MathF.Max(1, 1.6f * unit);
        var line = Lines.Even(path, step);
        var widths = new float[line.Count];
        var hand = _lines++;
        for (var i = 0; i < widths.Length; i++)
        {
            var (share, way) = (i / MathF.Max(1, widths.Length - 1), i * step / unit);
            line[i] += new Vector2(SoftNoise.At(way * 0.07f, hand * 7.3f, 11), SoftNoise.At(way * 0.07f, hand * 7.3f, 12)) * shake * unit * 1.6f;
            line[i] += new Vector2(SoftNoise.At(way * 0.25f, hand * 3.1f, 13), SoftNoise.At(way * 0.25f, hand * 3.1f, 14)) * shake * unit * 0.45f;
            var end = taper <= 0 ? 1 : Math.Clamp(MathF.Min(share, 1 - share) / taper, 0, 1);
            widths[i] = width * unit * (0.35f + (0.65f * MathF.Sqrt(end))) * (1 + (0.28f * SoftNoise.At(way * 0.06f, hand * 5.7f, 15))) * (press?.Invoke(share) ?? 1);
        }
        Trace(line, widths, color, cover);
    }

    /// <summary>Fills a form with one color.</summary>
    public void Fill(IReadOnlyList<Vector2> form, Vector3 color, float cover = 1) => Fill(form, _ => (color, cover));

    /// <summary>Fills a form. The paint says the color and the cover of each place.</summary>
    public void Fill(IReadOnlyList<Vector2> form, Func<Vector2, (Vector3 Color, float Cover)> paint)
    {
        const int cuts = 4;
        var (left, top, right, bottom) = Around(form, 0);
        if (left > right || top > bottom)
        {
            return;
        }
        var row = new float[right - left + 1];
        List<float> crossings = [];
        for (var y = top; y <= bottom; y++)
        {
            Array.Clear(row);
            for (var cut = 0; cut < cuts; cut++)
            {
                Cross(form, y + ((cut + 0.5f) / cuts), crossings);
                for (var i = 0; i + 1 < crossings.Count; i += 2)
                {
                    var (from, to) = (MathF.Max(crossings[i], left), MathF.Min(crossings[i + 1], right + 1));
                    for (var x = (int)from; x <= right && x < to; x++)
                    {
                        row[x - left] += MathF.Max(0, MathF.Min(to, x + 1) - MathF.Max(from, x)) / cuts;
                    }
                }
            }
            for (var x = left; x <= right; x++)
            {
                if (row[x - left] > 0)
                {
                    var (color, cover) = paint(new(x + 0.5f, y + 0.5f));
                    Lay((y * Side) + x, color, cover * row[x - left]);
                }
            }
        }
    }

    /// <summary>Rows of red, green, blue and cover bytes, from the north-west corner.</summary>
    public byte[] Bytes()
    {
        var bytes = new byte[_colors.Length * 4];
        for (var i = 0; i < _colors.Length; i++)
        {
            var color = (Vector3.Clamp(_colors[i], Vector3.Zero, Vector3.One) * 255) + new Vector3(0.5f);
            (bytes[4 * i], bytes[(4 * i) + 1], bytes[(4 * i) + 2]) = ((byte)color.X, (byte)color.Y, (byte)color.Z);
            bytes[(4 * i) + 3] = (byte)((Math.Clamp(_solid[i], 0, 1) * 255) + 0.5f);
        }
        return bytes;
    }

    private static void Cross(IReadOnlyList<Vector2> form, float y, List<float> crossings)
    {
        crossings.Clear();
        for (var i = 0; i < form.Count; i++)
        {
            var (a, b) = (form[i], form[(i + 1) % form.Count]);
            if (a.Y <= y != b.Y <= y)
            {
                crossings.Add(a.X + ((y - a.Y) * (b.X - a.X) / (b.Y - a.Y)));
            }
        }
        crossings.Sort();
    }

    // The parts of one line cross each other, so the whole line gets its cover first and its color once.
    private void Trace(List<Vector2> line, float[] widths, Vector3 color, float cover)
    {
        var (left, top, right, bottom) = Around(line, widths.Max() + 2);
        for (var i = 1; i < line.Count; i++)
        {
            var (a, way) = (line[i - 1], line[i] - line[i - 1]);
            var length = MathF.Max(1e-5f, way.LengthSquared());
            var (l, t, r, b) = Around([line[i - 1], line[i]], (MathF.Max(widths[i - 1], widths[i]) / 2) + 1);
            for (var y = t; y <= b; y++)
            {
                for (var x = l; x <= r; x++)
                {
                    var from = new Vector2(x + 0.5f, y + 0.5f) - a;
                    var share = Math.Clamp(Vector2.Dot(from, way) / length, 0, 1);
                    var half = float.Lerp(widths[i - 1], widths[i], share) / 2;
                    var ink = Math.Clamp(half - (from - (way * share)).Length() + 0.5f, 0, 1) * MathF.Min(1, half * 2 / 0.9f);
                    ref var most = ref _cover[(y * Side) + x];
                    most = MathF.Max(most, ink);
                }
            }
        }
        for (var y = top; y <= bottom; y++)
        {
            for (var x = left; x <= right; x++)
            {
                ref var ink = ref _cover[(y * Side) + x];
                if (ink > 0)
                {
                    var dry = 0.88f + (0.12f * SoftNoise.At(x / (5 * unit), y / (5 * unit), 21));
                    Lay((y * Side) + x, color, ink * cover * dry);
                    ink = 0;
                }
            }
        }
    }

    // The pixels around some places, inside the part where the pen draws.
    private (int Left, int Top, int Right, int Bottom) Around(IReadOnlyList<Vector2> places, float more)
    {
        var (low, high) = (new Vector2(float.MaxValue), new Vector2(float.MinValue));
        foreach (var place in places)
        {
            (low, high) = (Vector2.Min(low, place), Vector2.Max(high, place));
        }
        (low, high) = (Vector2.Clamp(low - new Vector2(more), new(From), new(To)), Vector2.Clamp(high + new Vector2(more), new(From - 1), new(To - 1)));
        return ((int)low.X, (int)low.Y, (int)high.X, (int)high.Y);
    }
}
