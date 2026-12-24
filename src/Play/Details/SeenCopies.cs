using System.Numerics;

namespace Terra.Play.Details;

/// <summary>
/// Knows which copies of a group are in the picture, because the card draws each copy that it gets. A new choice gives the
/// card all numbers of the group again. So a choice keeps some room around the picture, and it stays until the camera
/// used up this room.
/// </summary>
public sealed class SeenCopies
{
    /// <summary>The space around the picture, in metres, where a copy already counts as seen.</summary>
    private const float Room = 2;

    private readonly Vector3[] _middles;
    private readonly float _around;
    private readonly bool[] _seen;
    private readonly Vector3 _middle;
    private readonly float _reach;

    // True or false when all copies have the same answer.
    private bool? _all = false;

    /// <param name="middles">The middle of each copy.</param>
    /// <param name="around">No part of a copy is farther from its middle.</param>
    public SeenCopies(Vector3[] middles, float around)
    {
        (_middles, _around, _seen) = (middles, around, new bool[middles.Length]);
        (_middle, _reach) = DetailGroup.Around(middles);
        _reach += around;
    }

    public bool this[int copy] => _seen[copy];

    /// <summary>The whole group is outside the picture.</summary>
    public bool IsNone => _all == false;

    /// <summary>
    /// Looks at the sides of the picture, or of the space of the shadows. It returns true when another copy is seen now.
    /// A group beyond `farthest` stays whole.
    /// </summary>
    public bool Follow(ReadOnlySpan<Vector4> planes, Vector3 eye, float farthest)
    {
        var away = Outside(planes, _middle);
        if (away > _reach + Room)
        {
            return SetAll(false);
        }
        if (away < -_reach || Vector3.Distance(eye, _middle) - _reach > farthest)
        {
            return SetAll(true);
        }
        if (!IsOld(planes))
        {
            return false;
        }
        _all = null;
        var isNew = false;
        for (var i = 0; i < _seen.Length; i++)
        {
            var seen = Outside(planes, _middles[i]) - _around < Room;
            isNew |= seen != _seen[i];
            _seen[i] = seen;
        }
        return isNew;
    }

    // A copy came into the picture, or the card draws one that is far outside.
    private bool IsOld(ReadOnlySpan<Vector4> planes)
    {
        for (var i = 0; i < _seen.Length; i++)
        {
            var away = Outside(planes, _middles[i]) - _around;
            if (_seen[i] ? away > 3 * Room : away < 0)
            {
                return true;
            }
        }
        return false;
    }

    private bool SetAll(bool seen)
    {
        if (_all == seen)
        {
            return false;
        }
        _all = seen;
        Array.Fill(_seen, seen);
        return true;
    }

    // The distance to the side of the picture that is the farthest behind the place. It is negative inside.
    private static float Outside(ReadOnlySpan<Vector4> planes, Vector3 place)
    {
        var most = float.MinValue;
        foreach (var plane in planes)
        {
            most = MathF.Max(most, (plane.X * place.X) + (plane.Y * place.Y) + (plane.Z * place.Z) - plane.W);
        }
        return most;
    }
}
