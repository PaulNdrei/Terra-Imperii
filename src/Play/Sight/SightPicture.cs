using Terra.Play.Cities;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Sight;
using Terra.Sim.Terrain;

namespace Terra.Play.Sight;

/// <summary>
/// The map of what the city sees, as a picture for the shaders. Each corner of a square of the <see cref="SightMap"/> has
/// two values from 0 to 1: how well somebody sees it now, and how well the city knows the land. Both change softly.
/// </summary>
public sealed class SightPicture
{
    /// <summary>The picture needs so many looks from clear to pale.</summary>
    public const int LooksToChange = 2;

    /// <summary>The length of a square in metres.</summary>
    public const float Square = SightMap.SquareCells * Land.CellSize / 1000f;

    private const float Step = 1f / LooksToChange;
    private const float Beside = 0.6f;

    private readonly int _columns;
    private readonly int _rows;
    private float[] _seen;
    private float[] _known;

    public SightPicture(World world)
    {
        var land = world.All<Land>()[0].Component;
        (_columns, _rows) = (Squares(land.Columns), Squares(land.Rows));
        (_seen, _known) = Goal(world);
        Pixels = new byte[Width * Height * 4];
        Write(_seen, _known);
    }

    /// <summary>The corners from west to east.</summary>
    public int Width => _columns + 1;

    /// <summary>The corners from north to south.</summary>
    public int Height => _rows + 1;

    /// <summary>
    /// Four bytes for each corner, row after row: seen before and after the last step, and known before and after it.
    /// </summary>
    public byte[] Pixels { get; }

    /// <summary>One look later. It is false when nothing changes any more.</summary>
    public bool Follow(World world)
    {
        var (seen, known) = Goal(world);
        Move(_seen, seen);
        Move(_known, known);
        var wasMoving = false;
        for (var i = 0; i < seen.Length && !wasMoving; i++)
        {
            wasMoving = Pixels[i * 4] != Pixels[(i * 4) + 1] || Pixels[(i * 4) + 2] != Pixels[(i * 4) + 3];
        }
        var isMoving = !_seen.AsSpan().SequenceEqual(seen) || !_known.AsSpan().SequenceEqual(known);
        Write(seen, known);
        (_seen, _known) = (seen, known);
        return isMoving || wasMoving;
    }

    private static int Squares(int cells) => (cells + SightMap.SquareCells - 1) / SightMap.SquareCells;

    // The new values go only one step to the goal.
    private static void Move(float[] before, float[] goal)
    {
        for (var i = 0; i < goal.Length; i++)
        {
            goal[i] = Math.Clamp(goal[i], before[i] - Step, before[i] + Step);
        }
    }

    private void Write(float[] seen, float[] known)
    {
        for (var i = 0; i < seen.Length; i++)
        {
            Pixels[i * 4] = Byte(_seen[i]);
            Pixels[(i * 4) + 1] = Byte(seen[i]);
            Pixels[(i * 4) + 2] = Byte(_known[i]);
            Pixels[(i * 4) + 3] = Byte(known[i]);
        }
    }

    private static byte Byte(float share) => (byte)Math.Round(share * 255);

    private (float[] Seen, float[] Known) Goal(World world)
    {
        var (seen, known) = (new bool[_columns * _rows], new bool[_columns * _rows]);
        for (var i = 0; i < seen.Length; i++)
        {
            var view = Sights.Of(world, Ownership.FirstCity, Middle(i));
            (seen[i], known[i]) = (view == View.Seen, view != View.Unknown);
        }
        var (clear, drawn) = (Soft(seen), Soft(known));
        // In a dark forest, a person sees only some steps. And a messenger far away does not look for the city. The player
        // must find both, so the ground under their feet is always clear. On an empty map, it is empty again when they are gone.
        foreach (var (person, _) in world.Ours<Citizen>())
        {
            var at = world.Get<Position>(person);
            var (c, r) = (at.X / (int)(Square * 1000), at.Z / (int)(Square * 1000));
            for (var i = 0; i < 16; i++)
            {
                var (east, south) = ((i % 4) - 1, (i / 4) - 1);
                if (c + east >= 0 && r + south >= 0 && c + east < Width && r + south < Height)
                {
                    var corner = ((r + south) * Width) + c + east;
                    var share = east is 0 or 1 && south is 0 or 1 ? 1 : Beside;
                    (clear[corner], drawn[corner]) = (Math.Max(clear[corner], share), Math.Max(drawn[corner], share));
                }
            }
        }
        Close(clear, 0);
        Close(drawn, Vision.Of(world).IsMapKnown ? 1 : 0);
        return (clear, drawn);
    }

    // The land goes on outside the map, with the values of its edge. So the edge is as the land that nobody saw.
    private void Close(float[] corners, float value)
    {
        for (var i = 0; i < corners.Length; i++)
        {
            if (i % Width == 0 || i % Width == Width - 1 || i < Width || i >= corners.Length - Width)
            {
                corners[i] = value;
            }
        }
    }

    private Position Middle(int square) => new(
        (int)(((square % _columns) + 0.5f) * Square * 1000),
        (int)(((square / _columns) + 0.5f) * Square * 1000));

    // A corner has a value only when all squares around it have one. So the soft border is always inside, and the picture
    // never shows a part of a square that the rules hide.
    private float[] Soft(bool[] squares)
    {
        var inside = new bool[Width * Height];
        for (var i = 0; i < inside.Length; i++)
        {
            var (c, r) = (i % Width, i / Width);
            inside[i] = true;
            for (var j = 0; j < 4 && inside[i]; j++)
            {
                // Outside the map, the nearest square counts.
                var (column, row) = (Math.Clamp(c - (j % 2), 0, _columns - 1), Math.Clamp(r - (j / 2), 0, _rows - 1));
                inside[i] = squares[(row * _columns) + column];
            }
        }
        var soft = new float[inside.Length];
        for (var i = 0; i < soft.Length; i++)
        {
            if (!inside[i])
            {
                continue;
            }
            var (c, r, sum) = (i % Width, i / Width, 0);
            for (var j = 0; j < 9; j++)
            {
                var (east, south) = ((j % 3) - 1, (j / 3) - 1);
                var (column, row) = (Math.Clamp(c + east, 0, Width - 1), Math.Clamp(r + south, 0, Height - 1));
                sum += inside[(row * Width) + column] ? 4 >> (Math.Abs(east) + Math.Abs(south)) : 0;
            }
            soft[i] = sum / 16f;
        }
        return soft;
    }
}
