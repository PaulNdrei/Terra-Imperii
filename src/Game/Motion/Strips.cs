using Godot;
using Terra.Play.Motion;

namespace Terra.Game.Motion;

/// <summary>Cuts one place out of ten pictures and puts them in two rows of five, so that an agent sees the motion.</summary>
internal static class Strips
{
    public const int Pictures = 10;
    private const int InRow = 5;
    private const int Cell = 300;
    private const int Bar = 10;
    private const int Gap = 4;
    private const int Least = 64;

    // A larger cut would make each thing too small to judge.
    private const int Most = 340;
    private static readonly Color Before = new("5b6b86");
    private static readonly Color After = new("e0662f");

    /// <param name="pictures">The ten pictures, the oldest first.</param>
    /// <param name="patch">The place in the picture.</param>
    /// <param name="firstAfter">The bar below a picture becomes orange from this one, or null for a flicker.</param>
    public static Image Make(IReadOnlyList<Image> pictures, Patch patch, int? firstAfter)
    {
        var (wide, high) = (pictures[0].GetWidth(), pictures[0].GetHeight());
        var side = Math.Clamp((int)(patch.Length * 1.7f), Least, Math.Min(Most, high));
        var (x, y) = patch.Length * 1.7f > Most ? patch.Worst : patch.Middle;
        var corner = new Vector2I(
            Math.Clamp(x - (side / 2), 0, wide - side), Math.Clamp(y - (side / 2), 0, high - side));
        var rows = (Pictures + InRow - 1) / InRow;
        var strip = Image.CreateEmpty((InRow * (Cell + Gap)) - Gap, rows * (Cell + Bar + Gap), false, Image.Format.Rgba8);
        for (var i = 0; i < pictures.Count; i++)
        {
            using var part = pictures[i].GetRegion(new(corner, new(side, side)));
            part.Resize(Cell, Cell, side < Cell ? Image.Interpolation.Nearest : Image.Interpolation.Lanczos);
            if (i == pictures.Count - 1)
            {
                Frame(part, patch, corner, (float)Cell / side);
            }
            var at = new Vector2I(i % InRow * (Cell + Gap), i / InRow * (Cell + Bar + Gap));
            strip.BlitRect(part, new(0, 0, Cell, Cell), at);
            strip.FillRect(new(at + new Vector2I(0, Cell), new(Cell, Bar)), i >= firstAfter ? After : Before);
        }
        return strip;
    }

    // The last picture shows where to look. The other ones stay clean.
    private static void Frame(Image part, Patch patch, Vector2I corner, float scale)
    {
        const int line = 2;
        var first = ((new Vector2(patch.Left, patch.Top) - corner) * scale).Max(Vector2.Zero);
        var last = ((new Vector2(patch.Right, patch.Bottom) - corner) * scale).Min(Vector2.One * Cell);
        var box = new Rect2I((Vector2I)first, (Vector2I)(last - first));
        part.FillRect(new(box.Position, new(box.Size.X, line)), After);
        part.FillRect(new(box.Position, new(line, box.Size.Y)), After);
        part.FillRect(new(box.Position.X, box.End.Y - line, box.Size.X, line), After);
        part.FillRect(new(box.End.X - line, box.Position.Y, line, box.Size.Y), After);
    }
}
