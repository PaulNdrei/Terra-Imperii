namespace Terra.Play.Motion;

/// <summary>
/// Finds places that flicker, such as two faces in one plane. The camera takes some pictures while it moves less than
/// one pixel in one direction. An edge or a fade then changes a pixel in one direction only. A flicker changes it forth
/// and back.
/// </summary>
public static class FlickerFinder
{
    public const int Tile = 8;

    // The way forth and back of a mean pixel of the tile, for each picture, in steps of brightness (0 to 255).
    private const double Least = 1.5;

    // Rounding and the noise of the screen change a pixel by one or two steps. Nobody can see that.
    private const int Quiet = 3;

    private static readonly (int Right, int Down)[] Corners = [(-1, -1), (1, -1), (-1, 1), (1, 1)];

    public static IReadOnlyList<Patch> Find(IReadOnlyList<Frame> frames)
    {
        var (wide, high) = (frames[0].Wide, frames[0].High);
        var columns = wide / Tile;
        var scores = new double[columns * (high / Tile)];
        Parallel.For(0, high / Tile, row =>
        {
            for (var y = row * Tile; y < (row + 1) * Tile; y++)
            {
                for (var x = 0; x < columns * Tile; x++)
                {
                    scores[(row * columns) + (x / Tile)] += ForthAndBack(frames, x, y);
                }
            }
        });
        for (var i = 0; i < scores.Length; i++)
        {
            scores[i] = (scores[i] / (Tile * Tile * (frames.Count - 1))) - Least;
        }
        return Patch.Join(scores, columns, Tile);
    }

    private static int ForthAndBack(IReadOnlyList<Frame> frames, int x, int y)
    {
        var (way, sum) = (0, 0);
        for (var i = 1; i < frames.Count; i++)
        {
            var step = Step(frames[i - 1], frames[i], x, y);
            if (step != 0 && IsWide(frames[i - 1], frames[i], x, y, Math.Sign(step)))
            {
                way += Math.Abs(step);
                sum += step;
            }
        }
        return way - Math.Abs(sum);
    }

    // A blade of grass is thinner than a pixel, so its pixels come and go one by one. A face that comes and goes changes
    // at least two pixels in each direction together.
    private static bool IsWide(Frame before, Frame now, int x, int y, int sign)
    {
        bool Same(int right, int down) => Math.Sign(Step(before, now, x + right, y + down)) == sign;
        foreach (var (right, down) in Corners)
        {
            if (Same(right, 0) && Same(0, down) && Same(right, down))
            {
                return true;
            }
        }
        return false;
    }

    private static int Step(Frame before, Frame now, int x, int y)
    {
        if (x < 0 || y < 0 || x >= now.Wide || y >= now.High)
        {
            return 0;
        }
        var step = now.Light[(y * now.Wide) + x] - before.Light[(y * now.Wide) + x];
        return Math.Abs(step) > Quiet ? step : 0;
    }
}
