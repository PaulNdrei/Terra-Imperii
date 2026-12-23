using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.X86;

namespace Terra.Play.Motion;

/// <summary>
/// Finds things that jump in or out while the camera moves. It looks for each small tile of a picture in the picture
/// before, a few pixels around, so the movement of the camera does not count. What stays is the change of the tile
/// itself. A smooth movement or a slow fade changes a tile a little in each picture. A jump changes it in one picture only.
/// </summary>
public sealed class JumpFinder
{
    public const int Tile = 16;

    /// <summary>A trip must move the picture by fewer pixels than this from one picture to the next one.</summary>
    public const int Reach = 6;

    /// <summary>The answer for a picture comes after this many more pictures, because the change must be compared with them.</summary>
    public const int Later = 3;

    // The change of a jump, over the usual change of the same tile, in steps of brightness for each pixel (0 to 255).
    private const double Least = 5;

    // A tile with many small leaves always changes a little more or less, so its own usual change counts more than once.
    private const double Usual = 1.6;

    private readonly Queue<double[]> _changes = new();
    private Frame? _before;

    /// <summary>Forgets the pictures. Use it when the camera goes to another place at once.</summary>
    public void Restart()
    {
        _changes.Clear();
        _before = null;
    }

    /// <summary>Adds the next picture. It gives the jumps from the picture `Later + 1` before this one to the picture `Later` before it.</summary>
    public IReadOnlyList<Patch> Add(Frame frame)
    {
        if (_before is { } before)
        {
            _changes.Enqueue(Changes(before, frame));
        }
        _before = frame;
        if (_changes.Count < (2 * Later) + 1)
        {
            return [];
        }
        var window = _changes.ToArray();
        _changes.Dequeue();
        var scores = new double[window[0].Length];
        Parallel.For(0, scores.Length, () => new double[2 * Later], (i, _, others) =>
        {
            for (var k = 0; k < others.Length; k++)
            {
                others[k] = window[k < Later ? k : k + 1][i];
            }
            Array.Sort(others);

            // The second largest: another jump near this one in time must not hide it.
            scores[i] = window[Later][i] - (others[^2] * Usual) - Least;
            return others;
        }, _ => { });
        return Patch.Join(scores, frame.Wide / Tile, Tile);
    }

    private static double[] Changes(Frame before, Frame now)
    {
        var (wide, high) = (now.Wide / Tile, now.High / Tile);
        var changes = new double[wide * high];
        Parallel.For(0, high, row =>
        {
            for (var column = 0; column < wide; column++)
            {
                changes[(row * wide) + column] = Best(before, now, column * Tile, row * Tile) / (double)(Tile * Tile);
            }
        });
        return changes;
    }

    // The smallest difference between the tile and each place around it in the picture before.
    private static int Best(Frame before, Frame now, int left, int top)
    {
        var best = int.MaxValue;
        for (var y = Math.Max(0, top - Reach); y <= Math.Min(now.High - Tile, top + Reach); y++)
        {
            for (var x = Math.Max(0, left - Reach); x <= Math.Min(now.Wide - Tile, left + Reach); x++)
            {
                best = Math.Min(best, Difference(before, x, y, now, left, top, best));
            }
        }
        return best;
    }

    private static int Difference(Frame a, int ax, int ay, Frame b, int bx, int by, int enough)
    {
        var sum = 0;
        for (var row = 0; row < Tile && sum < enough; row++)
        {
            var one = a.Light.AsSpan(((ay + row) * a.Wide) + ax, Tile);
            var two = b.Light.AsSpan(((by + row) * b.Wide) + bx, Tile);
            if (Sse2.IsSupported)
            {
                var parts = Sse2.SumAbsoluteDifferences(
                    Vector128.LoadUnsafe(ref MemoryMarshal.GetReference(one)), Vector128.LoadUnsafe(ref MemoryMarshal.GetReference(two)));
                sum += parts.GetElement(0) + parts.GetElement(4);
                continue;
            }
            for (var i = 0; i < Tile; i++)
            {
                sum += Math.Abs(one[i] - two[i]);
            }
        }
        return sum;
    }
}
