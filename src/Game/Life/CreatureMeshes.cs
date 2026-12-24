using Godot;
using Terra.Game.Land;

namespace Terra.Game.Life;

/// <summary>
/// The shapes of the animals, from code. They look to -Z. The mark of a point (the second UV value) tells the shader
/// which part it is, and the first UV value tells how far it is from the start of that part.
/// </summary>
internal static class CreatureMeshes
{
    private const float Wool = 0.1f;
    private const float Leg = 0.3f;
    private const float Head = 0.6f;
    private const float Wing = 1;

    /// <summary>A bird. The span is the distance between the ends of its wings, in metres.</summary>
    public static ArrayMesh Bird(float span, Color back, Color belly, Color tips, Color beak)
    {
        var sculpt = new Sculpt();
        var size = span / 0.9f;
        Lump(sculpt, new(0, 0, 0), new Vector3(0.075f, 0.075f, 0.19f) * size, belly, back, 0);
        Lump(sculpt, new Vector3(0, 0.045f, -0.19f) * size, Vector3.One * 0.062f * size, belly, back, 0);
        var bill = sculpt.Add(new Vector3(0, 0.035f, -0.31f) * size, Vector3.Up, beak);
        var (a, b, c) = (
            sculpt.Add(new Vector3(-0.025f, 0.04f, -0.24f) * size, Vector3.Up, beak),
            sculpt.Add(new Vector3(0.025f, 0.04f, -0.24f) * size, Vector3.Up, beak),
            sculpt.Add(new Vector3(0, 0.065f, -0.24f) * size, Vector3.Up, beak));
        sculpt.Face(bill, a, c);
        sculpt.Face(bill, b, c);
        Flat(sculpt, size, back, 0, new(0, 0.02f, 0.13f), new(-0.07f, 0.02f, 0.34f), new(0.07f, 0.02f, 0.34f));
        for (var side = -1; side <= 1; side += 2)
        {
            // Two pieces for each wing, so that it bends.
            Vector3[] points = [new(0.05f, 0.03f, -0.11f), new(0.05f, 0.03f, 0.09f), new(0.24f, 0.03f, -0.13f), new(0.22f, 0.03f, 0.08f), new(0.45f, 0.03f, 0.03f)];
            var places = points.Select(point =>
            {
                var part = (point.X - 0.05f) / 0.4f;
                return sculpt.Add(point * new Vector3(side, 1, 1) * size, Vector3.Up, back.Lerp(tips, part * part), part, Wing);
            }).ToArray();
            sculpt.Face(places[0], places[1], places[2]);
            sculpt.Face(places[1], places[3], places[2]);
            sculpt.Face(places[2], places[3], places[4]);
        }
        return sculpt.Build();
    }

    public static ArrayMesh Butterfly()
    {
        var sculpt = new Sculpt();
        for (var side = -1; side <= 1; side += 2)
        {
            Vector3[] points = [new(0, 0, -0.03f), new(0, 0, 0.04f), new(0.10f, 0, -0.09f), new(0.11f, 0, 0.01f), new(0.07f, 0, 0.08f)];
            var places = points.Select((point, i) =>
                sculpt.Add(point * new Vector3(side, 1, 1), Vector3.Up, i < 2 ? new Color(0.35f, 0.28f, 0.25f) : Colors.White, point.X / 0.11f, Wing)).ToArray();
            sculpt.Face(places[0], places[3], places[2]);
            sculpt.Face(places[0], places[1], places[3]);
            sculpt.Face(places[1], places[4], places[3]);
        }
        return sculpt.Build();
    }

    /// <summary>A fish or a dolphin, one metre long. The shader bends it to follow its jump.</summary>
    public static ArrayMesh Swimmer(Color back, Color belly, float beak, float fin, bool flatTail)
    {
        var sculpt = new Sculpt();
        Lump(sculpt, new(0, 0, -0.05f), new(0.10f, 0.13f, 0.40f), belly, back, 0, 1);
        if (beak > 0)
        {
            sculpt.Tube(new(0, -0.02f, -0.36f), new(0, -0.03f, -0.44f - beak), 0.05f, 0.02f, 5, back.Lerp(belly, 0.3f), back.Lerp(belly, 0.4f));
        }
        sculpt.Tube(new(0, 0, 0.22f), new(0, 0, 0.46f), 0.07f, 0.02f, 5, back, back);
        Flat(sculpt, 1, back, 0, new(0, 0.08f, -0.04f), new(0, 0.08f, 0.14f), new(0, 0.12f + fin, 0.17f));
        for (var side = -1; side <= 1; side += 2)
        {
            var end = flatTail ? new Vector3(side * 0.15f, 0, 0.56f) : new Vector3(0, side * 0.13f, 0.58f);
            Flat(sculpt, 1, back, 0, new(0, 0, 0.42f), new(0, 0, 0.52f), end);
            Flat(sculpt, 1, back, 0, new(side * 0.07f, -0.05f, -0.16f), new(side * 0.07f, -0.06f, -0.06f), new(side * 0.2f, -0.13f, 0.03f));
        }
        return sculpt.Build();
    }

    public static ArrayMesh Deer()
    {
        var sculpt = new Sculpt();
        var (coat, light, dark) = (new Color("a8703f"), new Color("dcc09a"), new Color("6b4630"));
        Lump(sculpt, new(0, 0.86f, 0.02f), new(0.19f, 0.23f, 0.46f), light, coat, 0, 1);
        Lump(sculpt, new(0, 0.92f, -0.30f), new(0.17f, 0.21f, 0.22f), light, coat, 0);
        Lump(sculpt, new(0, 0.92f, 0.46f), new(0.06f, 0.09f, 0.08f), light, light, 0);
        sculpt.LeafMark = Head;
        Limb(sculpt, new(0, 0.98f, -0.40f), new(0, 1.36f, -0.60f), 0.105f, 0.07f, coat, Head);
        Lump(sculpt, new(0, 1.42f, -0.70f), new(0.075f, 0.08f, 0.15f), light, coat, Head);
        for (var side = -1; side <= 1; side += 2)
        {
            Marked(sculpt, Head, coat, new(side * 0.05f, 1.47f, -0.62f), new(side * 0.05f, 1.42f, -0.57f), new(side * 0.19f, 1.54f, -0.57f));
            Limb(sculpt, new(side * 0.04f, 1.48f, -0.63f), new(side * 0.14f, 1.74f, -0.56f), 0.018f, 0.012f, dark, Head);
            Limb(sculpt, new(side * 0.10f, 1.62f, -0.59f), new(side * 0.13f, 1.72f, -0.72f), 0.013f, 0.006f, dark, Head);
            foreach (var z in (float[])[-0.32f, 0.34f])
            {
                Limb(sculpt, new(side * 0.10f, 0.80f, z), new(side * 0.10f, 0.40f, z + 0.03f), 0.065f, 0.032f, coat, Leg);
                Limb(sculpt, new(side * 0.10f, 0.41f, z + 0.03f), new(side * 0.10f, 0, z), 0.030f, 0.026f, dark, Leg);
            }
        }
        return sculpt.Build();
    }

    public static ArrayMesh Rabbit()
    {
        var sculpt = new Sculpt();
        var (coat, light) = (new Color("9c805f"), new Color("e4d6bd"));
        Lump(sculpt, new(0, 0.15f, 0.04f), new(0.11f, 0.13f, 0.18f), light, coat, 0);
        Lump(sculpt, new(0, 0.18f, 0.22f), Vector3.One * 0.05f, light, Colors.White, 0);
        Lump(sculpt, new(0, 0.26f, -0.15f), new(0.07f, 0.075f, 0.09f), light, coat, Head);
        for (var side = -1; side <= 1; side += 2)
        {
            Marked(sculpt, Head, coat, new(side * 0.01f, 0.31f, -0.14f), new(side * 0.075f, 0.30f, -0.11f), new(side * 0.06f, 0.54f, -0.08f));
            Limb(sculpt, new(side * 0.05f, 0.12f, -0.09f), new(side * 0.05f, 0, -0.11f), 0.026f, 0.022f, coat, Leg);
            Limb(sculpt, new(side * 0.07f, 0.12f, 0.12f), new(side * 0.07f, 0.01f, 0.05f), 0.045f, 0.03f, coat, Leg);
        }
        return sculpt.Build();
    }

    /// <summary>A sheep. Its wool gets thin after the spring: see `creature.gdshader`.</summary>
    public static ArrayMesh Sheep()
    {
        var sculpt = new Sculpt();
        var (wool, shade, face, dark) = (new Color("f6efdf"), new Color("d3c4a8"), new Color("6a5346"), new Color("4a3a32"));
        Lump(sculpt, new(0, 0.470f, 0.04f), new(0.27f, 0.27f, 0.42f), shade, wool, Wool, 1);
        Lump(sculpt, new(0, 0.530f, -0.24f), new(0.22f, 0.23f, 0.22f), shade, wool, Wool);
        Lump(sculpt, new(0, 0.510f, 0.34f), new(0.23f, 0.23f, 0.19f), shade, wool, Wool);
        Lump(sculpt, new(0, 0.470f, 0.52f), new(0.05f, 0.09f, 0.06f), shade, wool, 0);
        Limb(sculpt, new(0, 0.530f, -0.34f), new(0, 0.730f, -0.52f), 0.13f, 0.095f, wool, Head);
        Lump(sculpt, new(0, 0.750f, -0.62f), new(0.078f, 0.085f, 0.16f), face, face, Head);
        Lump(sculpt, new(0, 0.835f, -0.53f), new(0.085f, 0.06f, 0.085f), shade, wool, Head);
        for (var side = -1; side <= 1; side += 2)
        {
            Marked(sculpt, Head, face, new(side * 0.06f, 0.810f, -0.56f), new(side * 0.06f, 0.760f, -0.52f), new(side * 0.20f, 0.740f, -0.52f));
            foreach (var z in (float[])[-0.24f, 0.30f])
            {
                Limb(sculpt, new(side * 0.12f, 0.370f, z), new(side * 0.12f, 0.02f, z), 0.055f, 0.042f, dark, Leg);
            }
        }
        return sculpt.Build();
    }

    private static void Lump(Sculpt sculpt, Vector3 center, Vector3 radius, Color low, Color high, float mark, int detail = 0)
    {
        sculpt.LeafMark = mark;
        sculpt.Lump(center, radius, detail, 0.04f, 3, (_, normal) => (low.Lerp(high, Mathf.Clamp((normal.Y * 0.8f) + 0.6f, 0, 1)), normal, mark > 0 ? 1 : 0));
    }

    private static void Limb(Sculpt sculpt, Vector3 from, Vector3 to, float thick, float thin, Color color, float mark)
    {
        sculpt.LeafMark = mark;
        sculpt.Tube(from, to, thick, thin, 4, color, color.Darkened(0.08f));
    }

    private static void Flat(Sculpt sculpt, float size, Color color, float mark, params Vector3[] points) =>
        Marked(sculpt, mark, color, [.. points.Select(point => point * size)]);

    private static void Marked(Sculpt sculpt, float mark, Color color, params Vector3[] points)
    {
        sculpt.LeafMark = mark;
        var places = points.Select(point => sculpt.Add(point, new Vector3(0, 1, 0.01f), color)).ToArray();
        sculpt.Face(places[0], places[1], places[2]);
    }
}
