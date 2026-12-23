using Godot;
using Terra.Game.Land;

namespace Terra.Game.Buildings;

/// <summary>
/// The stone base below a building on a slope, with steps at the door. The floor is at the highest ground of the
/// site, so no hill comes through a floor, and the base closes the space on the low side.
/// </summary>
internal static class Masonry
{
    private const float Course = 0.42f;
    private const float Step = 0.24f;
    private const float HighestStep = 0.37f;
    private const float Tread = 0.36f;
    private const int UsualSteps = 24;
    private const int MostSteps = 80;
    private static readonly Color Light = new("cdbf9f");
    private static readonly Color Shade = new("9c8c72");
    private static readonly Color Earth = new("8f7449");

    /// <summary>The highest ground below a building.</summary>
    public static float Floor(LandView land, Transform3D site, Rect2 ground)
    {
        return Samples(land, site, ground).Max() + 0.03f;
    }

    /// <summary>The height of the floor over the lowest ground.</summary>
    public static float Drop(LandView land, Transform3D site, Rect2 ground)
    {
        var lowest = Samples(land, site, ground).Min();
        return site.Origin.Y - lowest;
    }

    /// <summary>The base in the space of the site, whose height is the floor.</summary>
    public static ArrayMesh Base(LandView land, Transform3D site, Rect2 ground, Vector3 door)
    {
        var sculpt = new Sculpt();
        float Under(float x, float z)
        {
            var place = site * new Vector3(x, 0, z);
            return land.HeightAt(place.X, place.Z) - site.Origin.Y - 0.35f;
        }
        var inner = ground.Grow(-0.12f);
        Vector2[] corners = [inner.Position, new(inner.End.X, inner.Position.Y), inner.End, new(inner.Position.X, inner.End.Y)];
        for (var side = 0; side < 4; side++)
        {
            Wall(sculpt, corners[side], corners[(side + 1) % 4], side, Under);
        }
        var up = Vector3.Up;
        var top = corners.Select(corner => sculpt.Add(new(corner.X, -0.01f, corner.Y), up, Earth)).ToArray();
        sculpt.Face(top[0], top[1], top[2]);
        sculpt.Face(top[0], top[2], top[3]);
        Stairs(sculpt, new Vector3(door.X, 0, inner.End.Y), Under);
        return sculpt.Build();
    }

    private static IEnumerable<float> Samples(LandView land, Transform3D site, Rect2 ground)
    {
        for (var i = 0; i < 81; i++)
        {
            var place = site * new Vector3(ground.Position.X + (ground.Size.X * (i % 9) / 8), 0, ground.Position.Y + (ground.Size.Y * (i / 9) / 8));
            yield return land.HeightAt(place.X, place.Z);
        }
    }

    // Rows of blocks. Each block is one flat face with its own shade, and it stands out a little more or less.
    private static void Wall(Sculpt sculpt, Vector2 from, Vector2 to, int side, Func<float, float, float> under)
    {
        var along = (to - from).Normalized();
        var way = new Vector3(along.Y, 0, -along.X);
        var length = from.DistanceTo(to);
        var lowest = 0f;
        for (var at = 0f; at <= length; at += 0.5f)
        {
            var place = from + (along * at);
            lowest = Mathf.Min(lowest, under(place.X, place.Y));
        }
        for (var row = 0; row * Course < -lowest; row++)
        {
            var (high, low) = (-row * Course, -(row + 1) * Course);
            var at = -0.05f;
            for (var block = 0; at < length + 0.04f; block++)
            {
                var wide = 0.7f + (SoftNoise.Hash(block, (row * 7) + side, 410) * 0.6f) - (block == 0 ? row % 2 * 0.3f : 0);
                var end = Mathf.Min(at + wide, length + 0.05f);
                var middle = from + (along * (at + end) / 2);
                if (high > under(middle.X, middle.Y))
                {
                    var out1 = 0.03f + (SoftNoise.Hash(block, (row * 5) + side, 411) * 0.05f);
                    var color = Shade.Lerp(Light, 0.25f + (SoftNoise.Hash(block, row + (side * 31), 412) * 0.75f));
                    Block(sculpt, from, along, way, at + 0.02f, end - 0.02f, high - 0.015f, low + 0.015f, out1, color);
                }
                at = end;
            }
        }
        Block(sculpt, from, along, way, -0.02f, length + 0.02f, -0.02f, lowest, 0, Shade.Darkened(0.35f));
    }

    private static void Block(Sculpt sculpt, Vector2 from, Vector2 along, Vector3 way, float start, float end, float high, float low, float proud, Color color)
    {
        Vector3 At(float x, float y, float away) => new Vector3(from.X + (along.X * x), y, from.Y + (along.Y * x)) + (way * away);
        const float slant = 0.03f;
        var front = (int[])
        [
            sculpt.Add(At(start + slant, high - slant, proud), way, color), sculpt.Add(At(end - slant, high - slant, proud), way, color),
            sculpt.Add(At(end - slant, low + slant, proud), way, color.Darkened(0.1f)), sculpt.Add(At(start + slant, low + slant, proud), way, color.Darkened(0.1f)),
        ];
        sculpt.Face(front[0], front[1], front[2]);
        sculpt.Face(front[0], front[2], front[3]);
        if (proud <= 0)
        {
            return;
        }
        var crown = (int[])
        [
            sculpt.Add(At(start, high, 0), Vector3.Up, color.Lightened(0.1f)), sculpt.Add(At(end, high, 0), Vector3.Up, color.Lightened(0.1f)),
            sculpt.Add(At(end - slant, high - slant, proud), Vector3.Up, color.Lightened(0.1f)), sculpt.Add(At(start + slant, high - slant, proud), Vector3.Up, color.Lightened(0.1f)),
        ];
        sculpt.Face(crown[0], crown[1], crown[2]);
        sculpt.Face(crown[0], crown[2], crown[3]);
    }

    public static void Stairs(Sculpt sculpt, Vector3 door, Func<float, float, float> under)
    {
        const float half = 0.95f;
        foreach (var (near, high, ground, i) in Steps(door, under))
        {
            var color = Shade.Lerp(Light, 0.5f + (SoftNoise.Hash(i, 3, 413) * 0.5f));

            // Each step is a little wider than the one above it, else their sides lie in one plane and flicker.
            var wide = half + (i * 0.008f);
            BoxOf(sculpt, new(door.X - wide, ground - 0.4f, near - 0.02f), new(door.X + wide, high, near + Tread + 0.06f), color);
        }
    }

    /// <summary>
    /// The steps from the door to the land. On a hill that falls almost as fast as the stair, the steps are higher, so
    /// that the stair is not too long. It never ends in the air.
    /// </summary>
    public static IReadOnlyList<(float Near, float High, float Ground, int Number)> Steps(Vector3 door, Func<float, float, float> under)
    {
        List<(float, float, float, int)> steps = [];
        for (var rise = Step; rise <= HighestStep; rise += 0.03f)
        {
            steps.Clear();
            for (var i = 0; i < MostSteps; i++)
            {
                var (near, high) = (door.Z + (i * Tread), (-(i + 1) * rise) + 0.1f);
                var ground = under(door.X, near + Tread) + 0.35f;
                if (high < ground - 0.05f)
                {
                    break;
                }
                steps.Add((near, high, ground, i));
            }
            if (steps.Count <= UsualSteps)
            {
                break;
            }
        }
        return steps;
    }

    /// <summary>A box with five visible sides.</summary>
    public static void BoxOf(Sculpt sculpt, Vector3 low, Vector3 high, Color color)
    {
        void Side(Vector3 way, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color paint)
        {
            var (p, q, r, s) = (sculpt.Add(a, way, paint), sculpt.Add(b, way, paint), sculpt.Add(c, way, paint), sculpt.Add(d, way, paint));
            sculpt.Face(p, q, r);
            sculpt.Face(p, r, s);
        }
        var dark = color.Darkened(0.12f);
        Side(Vector3.Up, new(low.X, high.Y, low.Z), new(high.X, high.Y, low.Z), high, new(low.X, high.Y, high.Z), color.Lightened(0.06f));
        Side(Vector3.Back, new(low.X, low.Y, high.Z), new(high.X, low.Y, high.Z), high, new(low.X, high.Y, high.Z), color);
        Side(Vector3.Forward, low, new(high.X, low.Y, low.Z), new(high.X, high.Y, low.Z), new(low.X, high.Y, low.Z), dark);
        Side(Vector3.Right, new(high.X, low.Y, low.Z), new(high.X, low.Y, high.Z), high, new(high.X, high.Y, low.Z), dark);
        Side(Vector3.Left, low, new(low.X, low.Y, high.Z), new(low.X, high.Y, high.Z), new(low.X, high.Y, low.Z), dark);
    }
}
