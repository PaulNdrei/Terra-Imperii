using Godot;
using Terra.Play.Build;

namespace Terra.Game.Buildings;

/// <summary>Makes the meshes of one bridge from the pieces of its model.</summary>
/// <param name="work">The parts of the bridge.</param>
/// <param name="pieces">The pieces of the model.</param>
/// <param name="place">From the bridge to the node of the mesh.</param>
/// <param name="first">The number of the first variant, so that two bridges are not the same.</param>
internal sealed class DeckMeshes(DeckWork work, DeckPieces pieces, DeckPlace place, int first)
{
    private const float SpanLength = 4;
    private const float RampLength = 2;

    /// <summary>A bridge over flat water, for a photo.</summary>
    public static ArrayMesh Photo(DeckPieces pieces)
    {
        const float end = SpanLength + (2 * RampLength);
        var weld = new DeckPieces.Weld(pieces, (lateral, along, high) =>
            new(-lateral, high + (0.9f * Mathf.Sin(Mathf.Pi * Mathf.Clamp(along / end, 0, 1))), (end / 2) - along));
        weld.Lay("Beams", 0, RampLength, SpanLength);
        weld.Lay("Beams", RampLength, end - RampLength, SpanLength);
        weld.Lay("Beams", end - RampLength, end, SpanLength);
        weld.Lay("RampFloor", 0, RampLength, RampLength);
        weld.Lay("Floor1", RampLength, end - RampLength, SpanLength);
        weld.Lay("RampFloor", end, end - RampLength, RampLength);
        weld.Lay("RampRail", 0, RampLength, RampLength);
        weld.Lay("Rail1", RampLength, end - RampLength, SpanLength);
        weld.Lay("RampRail", end, end - RampLength, RampLength);
        weld.Stand("Heads", 0, 1);
        weld.Stand("Heads", end, -1);
        foreach (var along in (float[])[RampLength, end - RampLength])
        {
            weld.Stand("Cap1", along, 1);
        }
        return weld.Build();
    }

    /// <summary>The ready bridge.</summary>
    public ArrayMesh Whole()
    {
        var weld = new DeckPieces.Weld(pieces, place);
        foreach (var piece in work.Pieces)
        {
            Put(weld, piece);
        }
        return weld.Build();
    }

    /// <summary>A piece with all its things in place.</summary>
    public ArrayMesh Of(DeckPiece piece)
    {
        var weld = new DeckPieces.Weld(pieces, place);
        Put(weld, piece);
        return weld.Build();
    }

    /// <summary>One thing of a piece at its last place: a log, a board, a pile, or the rail of one side.</summary>
    public ArrayMesh Of(DeckItem item)
    {
        var piece = work.Pieces.First(piece => piece.Part == item.Part && piece.Span == item.Span);
        var boards = work.Boards(item.Span);

        // The floor rises in a curve, but nobody carries a bent log.
        Vector3 Straight(float lateral, float along, float high) =>
            place(lateral, piece.From, high).Lerp(place(lateral, piece.To, high), (along - piece.From) / (piece.To - piece.From));
        var weld = new DeckPieces.Weld(pieces, item.Part is DeckPart.Beams or DeckPart.Rail ? Straight : place)
        {
            IsPart = (lateral, along) => item.Part switch
            {
                DeckPart.Cap => true,
                DeckPart.Beams => item.Number == (lateral < -0.33f ? 0 : lateral < 0.36f ? 1 : 2),
                DeckPart.Floor => item.Number == Mathf.Clamp(Mathf.FloorToInt((along - piece.From) / (piece.To - piece.From) * boards), 0, boards - 1),
                _ => item.Number == (lateral < 0 ? 0 : 1),
            },
        };
        Put(weld, piece);
        return weld.Build();
    }

    private void Put(DeckPieces.Weld weld, DeckPiece piece)
    {
        var (part, span, from, to) = piece;
        var number = span + first;
        var isRamp = work.IsRamp(span);
        var length = isRamp ? RampLength : SpanLength;

        // The model of a ramp begins on the bank.
        var (start, end) = work.IsLast(span) ? (to, from) : (from, to);
        switch (part)
        {
            case DeckPart.Piles or DeckPart.Cap:
                weld.Stand(pieces.Pick($"{part}", number), to, 1);
                break;
            case DeckPart.Beams:
                weld.Lay("Beams", from, to, SpanLength);
                break;
            case DeckPart.Floor:
                weld.Lay(isRamp ? "RampFloor" : pieces.Pick("Floor", number), start, end, length);
                break;
            default:
                weld.Lay(isRamp ? "RampRail" : pieces.Pick("Rail", number), start, end, length);
                if (isRamp)
                {
                    // The first posts on the bank.
                    weld.Stand("Heads", start, work.IsLast(span) ? -1 : 1);
                }
                break;
        }
    }
}
