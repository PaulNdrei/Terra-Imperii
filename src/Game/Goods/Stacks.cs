using Godot;
using Terra.Game.Land;
using Terra.Sim.Goods;

namespace Terra.Game.Goods;

/// <summary>The form of a stack. A full block gets a neighbor along X, so no unit ever goes too high.</summary>
/// <param name="Wide">The units along X. Logs lie along X, so for them it is the logs side by side.</param>
/// <param name="Deep">The units along Z. Logs do not use it.</param>
/// <param name="Layers">The most layers.</param>
/// <param name="HasPosts">Posts hold the sides of the logs, so all layers have almost the same width.</param>
/// <param name="Apart">From one log to the next one, in logs. With more room between them, a rack is lower.</param>
/// <param name="Units">The units that one piece stands for, or 0 for the usual number. A piece that is not full is smaller.</param>
/// <param name="Bend">Not 0: the pieces stand on a part of a circle with this radius, away from its front.</param>
internal readonly record struct Form(
    int Wide, int Deep, int Layers, bool HasPosts = false, float Apart = 1.02f, int Units = 0, float Bend = 0);

/// <summary>One piece of a good in a stack.</summary>
/// <param name="Place">Its foot, in the space of the stack. The size is in it too.</param>
/// <param name="Block">The block that it belongs to. Each block stands on its own piece of ground.</param>
internal readonly record struct Unit(Transform3D Place, int Block);

/// <summary>
/// How people put many units of a good together. Each unit lies on the ground or on units below it, and a new unit never
/// moves the old ones. The places are around zero, on flat ground.
/// </summary>
internal static class Stacks
{
    private const float Log = GoodMeshes.LogRadius * 2;
    private const float Post = 0.06f;

    // The smallest piece that is almost empty has more than half of the full size, else nobody sees it.
    private const float Emptiest = 0.5f;

    /// <summary>The form of a pile on the ground.</summary>
    public static Form Loose(Good good) => good switch
    {
        Good.Wood => new(5, 1, 5),
        Good.Stone => new(3, 2, 4),
        Good.Bread => new(3, 2, 2),
        Good.Tool => new(1, 3, 6),
        Good.Spear => new(1, 10, 1),
        Good.Sword or Good.Sling => new(1, 3, 6),
        Good.Shield => new(2, 1, 6),
        Good.Water => new(3, 3, 1),
        _ => new(3, 2, 2),
    };

    /// <summary>The room of one unit, with a little air around it. One layer is as high as Y.</summary>
    public static Vector3 Size(Good good) => good switch
    {
        Good.Wood => new(2.04f, Log, Log),
        Good.Stone => new(0.8f, 0.44f, 0.61f),
        Good.Bread => new(0.68f, 0.43f, 0.68f),
        Good.Tool => new(1.02f, 0.06f, 0.37f),
        Good.Spear => new(2, 0.055f, 0.2f),
        Good.Sword => new(0.76f, 0.055f, 0.24f),
        Good.Sling => new(0.42f, 0.045f, 0.28f),
        Good.Shield => new(0.74f, 0.085f, 0.74f),
        Good.Water => new(0.47f, 0.62f, 0.44f),
        _ => new(0.52f, 0.47f, 0.46f),
    };

    /// <summary>The place of each unit. It is empty for no units.</summary>
    public static IEnumerable<Unit> Of(Good good, int amount, int seed, Form form)
    {
        var slots = Block(good, form).ToArray();
        var full = PieceUnits(good, form);
        for (var i = 0; i * full < amount; i++)
        {
            var (slot, block) = (slots[i % slots.Length], i / slots.Length);
            var place = Loosely(good, i, seed, slot + Middle(good, form, block));
            yield return new(place * Part(good, Math.Min(amount - (i * full), full) / (float)full), block);
        }
    }

    /// <summary>The units that one full piece stands for.</summary>
    public static int PieceUnits(Good good, Form form) => form.Units > 0 ? form.Units : GoodMeshes.Units(good);

    /// <summary>The units of one full block.</summary>
    public static int Most(Good good, Form form) => Block(good, form).Count() * PieceUnits(good, form);

    /// <summary>Half of the ground below one block.</summary>
    public static Vector2 Half(Good good, Form form)
    {
        var size = Size(good);
        return good == Good.Wood ? new(GoodMeshes.LogLength / 2, Side(form)) : new Vector2(form.Wide * size.X, form.Deep * size.Z) / 2;
    }

    /// <summary>The middle of a block in the space of the stack.</summary>
    public static Vector3 Middle(Good good, Form form, int block) => new(block * Length(good, form), 0, 0);

    /// <summary>The posts beside the logs. X and Z are the foot, and Y is the height.</summary>
    public static IEnumerable<(Vector3 Post, int Block)> Posts(int amount, Form form)
    {
        if (!form.HasPosts || amount == 0)
        {
            yield break;
        }
        var most = Most(Good.Wood, form);
        var side = Side(form) + (Post / 2) + 0.004f;
        for (var block = 0; block * most < amount; block++)
        {
            for (var i = 0; i < 4; i++)
            {
                yield return (new((block * Length(Good.Wood, form)) + (i < 2 ? -0.62f : 0.62f), ((form.Layers - 1) * Rise(form)) + 0.36f, i % 2 == 0 ? -side : side), block);
            }
        }
    }

    public static ArrayMesh OnePost()
    {
        var sculpt = new Sculpt();
        var wood = new Color("8a5f3a");
        Buildings.Masonry.BoxOf(sculpt, new(-Post / 2, -0.4f, -Post / 2), new(Post / 2, 1, Post / 2), wood);
        return sculpt.Build();
    }

    // The height that a log in the gap of two logs adds, with a little air.
    private static float Rise(Form form) => Log * (Mathf.Sqrt(1 - (form.Apart * form.Apart / 4)) + 0.02f);

    // From the middle of a row of logs to its side.
    private static float Side(Form form) => ((form.Wide - 1) * form.Apart * Log / 2) + GoodMeshes.LogRadius;

    // A block of stone that is not full is a flat slab, and a log is shorter. A sack or a basket is smaller.
    private static Transform3D Part(Good good, float part) => new(
        Basis.FromScale(good switch
        {
            Good.Stone => new(1, part, 1),
            Good.Wood => new(Mathf.Lerp(Emptiest, 1, part), 1, 1),
            _ => Vector3.One * Mathf.Lerp(Emptiest, 1, part),
        }), Vector3.Zero);

    private static float Length(Good good, Form form) => (good == Good.Wood ? 1 : form.Wide) * Size(good).X;

    private static IEnumerable<Vector3> Block(Good good, Form form) => good switch
    {
        _ when form.Bend > 0 => Arc(form, Size(good).X),
        Good.Wood => Logs(form),
        Good.Grain or Good.Flour => Sacks(form),
        _ => Boxes(form.Wide, form.Deep, form.Layers, Size(good)),
    };

    // Each log lies in the gap of two logs below it. At the side, it lies on one log and against a post.
    private static IEnumerable<Vector3> Logs(Form form)
    {
        for (var layer = 0; layer < form.Layers; layer++)
        {
            var count = form.HasPosts ? form.Wide - (layer % 2) : form.Wide - layer;
            for (var i = 0; i < count; i++)
            {
                yield return new(0, layer * Rise(form), (i - ((count - 1) / 2f)) * form.Apart * Log);
            }
        }
    }

    private static IEnumerable<Vector3> Arc(Form form, float size)
    {
        for (var i = 0; i < form.Wide; i++)
        {
            var turn = (i - ((form.Wide - 1) / 2f)) * size / form.Bend;
            yield return new(Mathf.Sin(turn) * form.Bend, 0, -Mathf.Cos(turn) * form.Bend);
        }
    }

    // The necks of four sacks leave room for the foot of the next one.
    private static IEnumerable<Vector3> Sacks(Form form)
    {
        var size = Size(Good.Grain);
        for (var layer = 0; layer < form.Layers; layer++)
        {
            foreach (var place in Boxes(form.Wide - layer, form.Deep - layer, 1, size))
            {
                yield return place with { Y = layer * size.Y };
            }
        }
    }

    private static IEnumerable<Vector3> Boxes(int wide, int deep, int layers, Vector3 size)
    {
        for (var i = 0; i < wide * deep * layers; i++)
        {
            var (column, row, layer) = (i % wide, i / wide % deep, i / (wide * deep));
            yield return new((column - ((wide - 1) / 2f)) * size.X, layer * size.Y, (row - ((deep - 1) / 2f)) * size.Z);
        }
    }

    // Hands are not exact. The differences are so small that no unit loses its support or goes into another one.
    private static Transform3D Loosely(Good good, int i, int seed, Vector3 place)
    {
        float Any(int kind) => SoftNoise.Hash(i, seed, 330 + kind) - 0.5f;
        if (good == Good.Wood)
        {
            // The log turns around its own middle, which is one radius over its foot.
            var spin = new Basis(Vector3.Right, Any(0) * Mathf.Tau);
            var radius = new Vector3(0, GoodMeshes.LogRadius, 0);
            return new(spin, place + radius - (spin * radius) + new Vector3(Any(1) * 0.13f, 0, 0));
        }
        var turn = good switch { Good.Stone or Good.Clothes => 0.05f, Good.Tool or Good.Wool => 0.12f, Good.Spear => 0.03f, Good.Sword or Good.Sling => 0.12f, _ => Mathf.Tau };
        return new(new Basis(Vector3.Up, Any(2) * turn), place + (new Vector3(Any(0), 0, Any(1)) * 0.03f));
    }
}
