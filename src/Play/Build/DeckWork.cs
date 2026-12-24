using Terra.Sim.Buildings;
using Terra.Sim.Terrain;

namespace Terra.Play.Build;

/// <summary>A piece of a wooden bridge, in the order in which people build it.</summary>
public enum DeckPart
{
    Piles,
    Beams,
    Floor,
    Rail,
}

/// <summary>One piece from one place of the bridge to another one, in metres from the front end.</summary>
/// <param name="Part">What it is.</param>
/// <param name="Span">The number of the span. The first one and the last one are the ramps.</param>
/// <param name="From">The near end.</param>
/// <param name="To">The far end. Piles stand there.</param>
public readonly record struct DeckPiece(DeckPart Part, int Span, float From, float To);

/// <summary>
/// How a bridge grows from the first bank to the other one. Each piece rests on pieces that already stand, so nothing
/// hangs in the air, and the builders always have a floor.
/// </summary>
public sealed class DeckWork
{
    // The length that a span would like to have.
    private const float Span = 4;

    // When the work at a span begins, counted in spans. The piles of a span come before its floor, and the rail comes last.
    private static readonly float[] Moments = [0.1f, 0.4f, 0.75f, 1.9f];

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
                .Where(piece => piece.Part != DeckPart.Piles || piece.Span < _ends.Length - 2),
        ];
    }

    public float Length { get; }

    /// <summary>All pieces of the ready bridge.</summary>
    public IReadOnlyList<DeckPiece> Pieces { get; }

    public bool IsRamp(int span) => span == 0 || span == _ends.Length - 2;

    /// <summary>The piece stands after this part of the work, from 0 to 1.</summary>
    public bool Stands(DeckPiece piece, float progress) => progress >= 1 || progress > (piece.Span + Moments[(int)piece.Part]) / _ends.Length;

    /// <summary>The far end of the floor that people can walk on, in metres. It is 0 before the first board.</summary>
    public float FloorTo(float progress) =>
        Pieces.Where(piece => piece.Part == DeckPart.Floor && Stands(piece, progress)).Select(piece => piece.To).DefaultIfEmpty(0).Max();

    /// <summary>The last posts that a builder can touch from the floor, in metres. The first ones stand on the bank.</summary>
    public float PostsAt(float progress)
    {
        var floor = FloorTo(progress);
        return _ends[..^1].Where(end => end <= floor).Max();
    }

    /// <summary>The posts before these, or the first ones.</summary>
    public float PostsBefore(float at) => _ends.Where(end => end < at).DefaultIfEmpty(0).Max();
}
