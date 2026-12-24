using Godot;

namespace Terra.Game.Buildings;

/// <summary>The triangles of a part of a model, to find what a straight line meets.</summary>
/// <param name="corners">Three corners for each triangle.</param>
internal sealed class Faces(Vector3[] corners)
{
    // Eyes can be nearer to a wall than a camera likes. Then a part of the way is still free, so the camera does not fall
    // into the eyes at once.
    private const float MostShare = 0.8f;

    private Vector3[] _corners = corners;
    private int _count = corners.Length;

    /// <summary>How far the nearest triangle is, or null.</summary>
    /// <param name="from">The start of the line.</param>
    /// <param name="way">The direction, 1 long.</param>
    public float? FarTo(Vector3 from, Vector3 way) => Nearest(from, way, 0);

    /// <summary>
    /// How far a line can go before it is nearer than this to a body, or null when it meets none. The way out of a body
    /// does not count, because the rules let people walk a little into the rock.
    /// </summary>
    public float? FarTo(Vector3 from, Vector3 way, float room) => Nearest(from, way, room);

    /// <summary>Only the bodies that are at least this thick. A rope, a plank or a pole is not.</summary>
    public Faces Thick(float least)
    {
        // The triangles of one body have corners at the same places.
        var ids = new Dictionary<Vector3I, int>();
        var corner = _corners.Take(_count).Select(place => ids.TryAdd((Vector3I)(place * 2000).Round(), ids.Count) ? ids.Count - 1 : ids[(Vector3I)(place * 2000).Round()]).ToArray();
        var parent = Enumerable.Range(0, ids.Count).ToArray();
        int Body(int i)
        {
            while (parent[i] != i)
            {
                i = parent[i] = parent[parent[i]];
            }
            return i;
        }
        for (var i = 0; i < corner.Length; i += 3)
        {
            parent[Body(corner[i])] = parent[Body(corner[i + 2])] = Body(corner[i + 1]);
        }
        var bodies = Enumerable.Range(0, _count / 3).GroupBy(i => Body(corner[i * 3])).Where(body => Thickness([.. body]) >= least);
        return new([.. bodies.SelectMany(body => body).SelectMany(i => _corners.AsSpan(i * 3, 3).ToArray())]);
    }

    /// <summary>
    /// Takes only the triangles around a place from another part, and forgets the ones of before. A camera asks for them in
    /// each picture, so this uses the same memory again.
    /// </summary>
    public void Take(Faces all, Vector3 place, float reach)
    {
        if (_corners.Length < all._count)
        {
            _corners = new Vector3[all._count];
        }
        _count = 0;
        var (low, high) = (place - (Vector3.One * reach), place + (Vector3.One * reach));
        for (var i = 0; i < all._count; i += 3)
        {
            var (a, b, c) = (all._corners[i], all._corners[i + 1], all._corners[i + 2]);
            var (least, most) = (a.Min(b).Min(c), a.Max(b).Max(c));
            if (least.X < high.X && least.Y < high.Y && least.Z < high.Z && most.X > low.X && most.Y > low.Y && most.Z > low.Z)
            {
                (_corners[_count], _corners[_count + 1], _corners[_count + 2]) = (a, b, c);
                _count += 3;
            }
        }
    }

    // For a long bar, this is the length of a side.
    private float Thickness(int[] body)
    {
        var middle = body.Aggregate(Vector3.Zero, (sum, i) => sum + _corners[i * 3] + _corners[(i * 3) + 1] + _corners[(i * 3) + 2]) / (body.Length * 3);
        var (room, skin) = (0f, 0f);
        foreach (var i in body)
        {
            var (a, b, c) = (_corners[i * 3] - middle, _corners[(i * 3) + 1] - middle, _corners[(i * 3) + 2] - middle);
            room += a.Dot(b.Cross(c)) / 6;
            skin += (b - a).Cross(c - a).Length() / 2;
        }
        return 4 * Mathf.Abs(room) / Mathf.Max(skin, 1e-6f);
    }

    private float? Nearest(Vector3 from, Vector3 way, float room)
    {
        float? nearest = null;
        for (var i = 0; i < _count; i += 3)
        {
            var (one, two) = (_corners[i + 1] - _corners[i], _corners[i + 2] - _corners[i]);
            var across = way.Cross(two);
            var size = one.Dot(across);
            if (Mathf.Abs(size) < 1e-7f || (room > 0 && size > 0))
            {
                continue;
            }
            var to = from - _corners[i];
            var (u, turned) = (to.Dot(across) / size, to.Cross(one));
            var (v, far) = (way.Dot(turned) / size, two.Dot(turned) / size);
            if (u < 0 || v < 0 || u + v > 1 || far <= 0)
            {
                continue;
            }
            if (room > 0 && far * (1 - MostShare) < (nearest ?? float.MaxValue))
            {
                far = Before(i, from, way, far, room);
            }
            nearest = Mathf.Min(far, nearest ?? float.MaxValue);
        }
        return nearest;
    }

    // The last place on the line that is still this far from the triangle. A line that touches a wall from the side must stop
    // earlier than one that goes straight to it.
    private float Before(int i, Vector3 from, Vector3 way, float far, float room)
    {
        var (near, end) = (far * (1 - MostShare), far);
        for (var step = 0; step < 8; step++)
        {
            var middle = (near + end) / 2;
            (near, end) = Apart(i, from + (way * middle)) > room ? (middle, end) : (near, middle);
        }
        return near;
    }

    private float Apart(int i, Vector3 place)
    {
        var (a, b, c) = (_corners[i], _corners[i + 1], _corners[i + 2]);
        var up = (b - a).Cross(c - a);
        var isOver = (b - a).Cross(place - a).Dot(up) >= 0 && (c - b).Cross(place - b).Dot(up) >= 0 && (a - c).Cross(place - c).Dot(up) >= 0;
        return isOver
            ? Mathf.Abs((place - a).Dot(up)) / up.Length()
            : Mathf.Min(ToSide(a, b, place), Mathf.Min(ToSide(b, c, place), ToSide(c, a, place)));
    }

    private static float ToSide(Vector3 start, Vector3 end, Vector3 place)
    {
        var side = end - start;
        var share = Mathf.Clamp((place - start).Dot(side) / Mathf.Max(side.LengthSquared(), 1e-9f), 0, 1);
        return place.DistanceTo(start + (side * share));
    }
}
