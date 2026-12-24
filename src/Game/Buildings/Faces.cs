using Godot;

namespace Terra.Game.Buildings;

/// <summary>The triangles of a part of a model, to find what a straight line meets.</summary>
/// <param name="corners">Three corners for each triangle.</param>
internal sealed class Faces(Vector3[] corners)
{
    // Eyes can be nearer to a wall than a camera likes. Then a part of the way is still free, so the camera does not fall
    // into the eyes at once.
    private const float MostShare = 0.8f;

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
        var corner = corners.Select(place => ids.TryAdd((Vector3I)(place * 2000).Round(), ids.Count) ? ids.Count - 1 : ids[(Vector3I)(place * 2000).Round()]).ToArray();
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
        var bodies = Enumerable.Range(0, corners.Length / 3).GroupBy(i => Body(corner[i * 3])).Where(body => Thickness([.. body]) >= least);
        return new([.. bodies.SelectMany(body => body).SelectMany(i => corners.AsSpan(i * 3, 3).ToArray())]);
    }

    /// <summary>Only the triangles around a place.</summary>
    public Faces Near(Vector3 place, float reach)
    {
        var (low, high) = (place - (Vector3.One * reach), place + (Vector3.One * reach));
        return Where((a, b, c) =>
        {
            var (least, most) = (a.Min(b).Min(c), a.Max(b).Max(c));
            return least.X < high.X && least.Y < high.Y && least.Z < high.Z && most.X > low.X && most.Y > low.Y && most.Z > low.Z;
        });
    }

    // For a long bar, this is the length of a side.
    private float Thickness(int[] body)
    {
        var middle = body.Aggregate(Vector3.Zero, (sum, i) => sum + corners[i * 3] + corners[(i * 3) + 1] + corners[(i * 3) + 2]) / (body.Length * 3);
        var (room, skin) = (0f, 0f);
        foreach (var i in body)
        {
            var (a, b, c) = (corners[i * 3] - middle, corners[(i * 3) + 1] - middle, corners[(i * 3) + 2] - middle);
            room += a.Dot(b.Cross(c)) / 6;
            skin += (b - a).Cross(c - a).Length() / 2;
        }
        return 4 * Mathf.Abs(room) / Mathf.Max(skin, 1e-6f);
    }

    private Faces Where(Func<Vector3, Vector3, Vector3, bool> isWanted)
    {
        var chosen = new List<Vector3>();
        for (var i = 0; i < corners.Length; i += 3)
        {
            if (isWanted(corners[i], corners[i + 1], corners[i + 2]))
            {
                chosen.AddRange(corners.AsSpan(i, 3));
            }
        }
        return new([.. chosen]);
    }

    private float? Nearest(Vector3 from, Vector3 way, float room)
    {
        float? nearest = null;
        for (var i = 0; i < corners.Length; i += 3)
        {
            var (one, two) = (corners[i + 1] - corners[i], corners[i + 2] - corners[i]);
            var across = way.Cross(two);
            var size = one.Dot(across);
            if (Mathf.Abs(size) < 1e-7f || (room > 0 && size > 0))
            {
                continue;
            }
            var to = from - corners[i];
            var (u, turned) = (to.Dot(across) / size, to.Cross(one));
            var (v, far) = (way.Dot(turned) / size, two.Dot(turned) / size);
            if (u < 0 || v < 0 || u + v > 1 || far <= 0)
            {
                continue;
            }
            if (room > 0)
            {
                // A line that touches a wall from the side must stop earlier than one that goes straight to it.
                var apart = far * -size / one.Cross(two).Length();
                far *= 1 - Mathf.Min(room / apart, MostShare);
            }
            nearest = Mathf.Min(far, nearest ?? float.MaxValue);
        }
        return nearest;
    }
}
