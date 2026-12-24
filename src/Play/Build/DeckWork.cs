using Terra.Sim.Buildings;
using Terra.Sim.Terrain;

namespace Terra.Play.Build;

/// <summary>A piece of a wooden bridge, in the order in which people build it.</summary>
public enum DeckPart
{
    Beams,
    Floor,

    /// <summary>The posts at the far end of a span. They go down into the bed of the river.</summary>
    Piles,

    /// <summary>The beam between the piles, below the floor.</summary>
    Cap,
    Rail,
}

/// <summary>One piece from one place of the bridge to another one, in metres from the front end.</summary>
/// <param name="Part">What it is.</param>
/// <param name="Span">The number of the span. The first one and the last one are the ramps.</param>
/// <param name="From">The near end.</param>
/// <param name="To">The far end. Piles stand there.</param>
public readonly record struct DeckPiece(DeckPart Part, int Span, float From, float To);

/// <summary>
/// How a bridge grows from the first bank to the other one. The builders push the logs out from the floor that stands, lay
/// the boards, and then hit the piles into the river at the end of this new floor. So each work is near their hands.
/// </summary>
public sealed class DeckWork
{
    // The length that a span would like to have.
    private const float Span = 4;

    // The boards of the pieces "Floor" and "RampFloor" in `footbridge.py`.
    private const int SpanBoards = 15;
    private const int RampBoards = 7;

    // When each part begins and ends, counted in spans. The rail comes behind the people.
    private static readonly (float From, float To)[] Times = [(0, 0.12f), (0.12f, 0.5f), (0.5f, 0.9f), (0.9f, 1), (1.05f, 1.45f)];

    private readonly float[] _ends;

    public DeckWork(Building bridge)
    {
        const float cell = Land.CellSize / 1000f;
        var ramp = bridge.Kind.Deck!.Ramp * cell;
        Length = bridge.Kind.Depth * cell;
        var count = Math.Max(1, (int)MathF.Round((Length - (2 * ramp)) / Span));
        _ends = [0, .. Enumerable.Range(0, count + 1).Select(i => ramp + ((Length - (2 * ramp)) * i / count)), Length];
        Pieces =
        [
            .. Enumerable.Range(0, _ends.Length - 1).SelectMany(span => Enum.GetValues<DeckPart>().Select(part => new DeckPiece(part, span, _ends[span], _ends[span + 1])))
                .Where(piece => piece.Part is not (DeckPart.Piles or DeckPart.Cap) || !IsLast(piece.Span)),
        ];
    }

    public float Length { get; }

    /// <summary>All pieces of the ready bridge.</summary>
    public IReadOnlyList<DeckPiece> Pieces { get; }

    public bool IsRamp(int span) => span == 0 || IsLast(span);

    public bool IsLast(int span) => span == _ends.Length - 2;

    /// <summary>The boards of a span.</summary>
    public int Boards(DeckPiece floor) => IsRamp(floor.Span) ? RampBoards : SpanBoards;

    /// <summary>How much of this piece is made, from 0 to 1.</summary>
    /// <param name="piece">The piece.</param>
    /// <param name="progress">The part of the whole work, from 0 to 1.</param>
    public float Done(DeckPiece piece, float progress)
    {
        var (from, to) = Times[(int)piece.Part];
        var now = (progress * (_ends.Length - 2 + Times[^1].To)) - piece.Span;
        return progress >= 1 ? 1 : Math.Clamp((now - from) / (to - from), 0, 1);
    }

    /// <summary>The far end of the last board, in metres. It is 0 before the first one.</summary>
    public float FloorTo(float progress)
    {
        var end = 0f;
        foreach (var piece in Pieces)
        {
            if (piece.Part == DeckPart.Floor && Done(piece, progress) is var done and > 0)
            {
                var boards = Boards(piece);
                end = Math.Max(end, piece.From + ((piece.To - piece.From) * MathF.Floor(boards * done) / boards));
            }
        }
        return end;
    }

    /// <summary>
    /// Where people nail the boards now, in metres, or null while they work at the posts. They nail some boards from one
    /// place, because nobody walks after each board.
    /// </summary>
    public float? NailsAt(float progress)
    {
        const int stops = 3;
        foreach (var piece in Pieces)
        {
            if (piece.Part == DeckPart.Floor && Done(piece, progress) is >= 1f / stops and < 1 and var done)
            {
                // The last board that lies there. The floor is never shorter than the place of the feet.
                return Math.Min(piece.From + ((piece.To - piece.From) * MathF.Floor(done * stops) / stops), FloorTo(progress));
            }
        }
        return null;
    }

    /// <summary>The last posts that a builder can touch from the floor, in metres. The first ones stand on the bank.</summary>
    public float PostsAt(float progress)
    {
        var floor = FloorTo(progress);
        return _ends[..^1].Where(end => end <= floor).Max();
    }

    /// <summary>The posts before these, or the first ones.</summary>
    public float PostsBefore(float at) => _ends.Where(end => end < at).DefaultIfEmpty(0).Max();
}
