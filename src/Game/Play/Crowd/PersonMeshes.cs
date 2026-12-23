using Godot;
using Terra.Game.Goods;
using Terra.Game.Land;

namespace Terra.Game.Play.Crowd;

/// <summary>
/// The small figures of the first crowd, in metres. The alpha of a color is the part of the body in fifths: the body,
/// the left leg, the right leg, the left arm, the right arm and the head.
/// </summary>
internal static class PersonMeshes
{
    private const float Own = 0;
    private const float Cloth = 0.33f;
    private const float Skin = 0.66f;
    private const float Hair = 1;

    public static ArrayMesh Person(bool isWoman)
    {
        var sculpt = new Sculpt();
        var hem = isWoman ? 0.16f : 0.52f;
        foreach (var (side, part) in ((float, int)[])[(-1, 1), (1, 2)])
        {
            Limb(sculpt, new(side * 0.085f, 0.82f, 0), new(side * 0.085f, 0.07f, 0.0f), 0.075f, 0.05f, part, Skin, 1);
            sculpt.Lump(new(side * 0.085f, 0.045f, 0.045f), new(0.055f, 0.05f, 0.12f), 0, 0, 1, (_, normal) => (Part(new("6b4329"), part), normal, Own));
        }

        // The tunic: wide at the hem, narrow at the belt, and wide again at the shoulders.
        (float High, float Wide, float Deep, float Light)[] rings =
            [(hem, isWoman ? 0.25f : 0.235f, isWoman ? 0.21f : 0.19f, 0.78f), (0.92f, 0.17f, 0.13f, 0.92f), (0.96f, 0.172f, 0.132f, 0.95f), (1.28f, 0.215f, 0.14f, 1), (1.40f, 0.12f, 0.09f, 1)];
        for (var i = 1; i < rings.Length; i++)
        {
            Ring(sculpt, rings[i - 1], rings[i]);
        }
        Band(sculpt, 0.90f, 0.985f, 0.182f, 0.142f, new Color("7a4a2b"));
        foreach (var (side, part) in ((float, int)[])[(-1, 3), (1, 4)])
        {
            Limb(sculpt, new(side * 0.215f, 1.35f, 0), new(side * 0.25f, 1.08f, 0), 0.085f, 0.075f, part, Cloth, 0.95f);
            Limb(sculpt, new(side * 0.25f, 1.10f, 0), new(side * 0.26f, 0.80f, 0.02f), 0.05f, 0.042f, part, Skin, 1);
            sculpt.Lump(new(side * 0.262f, 0.76f, 0.02f), new(0.05f, 0.06f, 0.055f), 0, 0, 2, (_, normal) => (Part(Colors.White, part), normal, Skin));
        }
        Limb(sculpt, new(0, 1.36f, 0), new(0, 1.48f, 0.01f), 0.06f, 0.055f, 5, Skin, 0.88f);

        // A large head is easier to see from the camera of the player.
        sculpt.Lump(new(0, 1.60f, 0.015f), new(0.135f, 0.155f, 0.145f), 1, 0, 0, (point, normal) =>
        {
            var isHair = point.Z < 0.02f + ((point.Y - 1.60f) * 0.75f) && point.Y > (isWoman ? 1.50f : 1.55f);
            return (Part(new Color(1, 1, 1), 5), normal, isHair ? Hair : Skin);
        });
        sculpt.Lump(new(0, 1.645f, -0.03f), new(0.15f, 0.135f, 0.145f), 1, 0.05f, 4, (_, normal) => (Part(new(0.8f, 0, 0), 5), normal, Hair));
        if (isWoman)
        {
            sculpt.Lump(new(0, 1.64f, -0.17f), new(0.08f, 0.08f, 0.075f), 0, 0, 5, (_, normal) => (Part(new(0.6f, 0, 0), 5), normal, Hair));
        }
        foreach (var side in (float[])[-1, 1])
        {
            sculpt.Lump(new(side * 0.05f, 1.605f, 0.152f), new(0.014f, 0.02f, 0.01f), 0, 0, 6, (_, normal) => (Part(new("2a1a12"), 5), normal, Own));
        }
        return sculpt.Build();
    }

    /// <summary>A tool in the right hand. It moves as a part of the arm.</summary>
    public static ArrayMesh Tool(HeldTool tool)
    {
        var sculpt = new Sculpt();

        // The handle goes to the front, so with a high arm it points up. The iron looks to the ground.
        var hand = new Transform3D(new Basis(Vector3.Down, Vector3.Back, Vector3.Left), new(0.262f, 0.76f, 0.02f));
        Action<Sculpt, Transform3D, float> make = tool switch
        {
            HeldTool.Pick => Tools.Pick,
            HeldTool.Sickle => Tools.Sickle,
            HeldTool.Hammer => Tools.Hammer,
            _ => Tools.Axe,
        };
        make(sculpt, hand, 4 / 5f);
        return sculpt.Build();
    }

    private static Color Part(Color color, int part) => new(color, part / 5f);

    private static void Limb(Sculpt sculpt, Vector3 from, Vector3 to, float wide, float narrow, int part, float paint, float light)
    {
        const int sides = 6;
        var along = (to - from).Normalized();
        var first = new int[(sides + 1) * 2];
        for (var i = 0; i <= sides; i++)
        {
            var way = along.Cross(Vector3.Forward).Normalized().Rotated(along, Mathf.Tau * i / sides);
            first[i * 2] = sculpt.Add(from + (way * wide), way, Part(new(light, light, light), part), paint);
            first[(i * 2) + 1] = sculpt.Add(to + (way * narrow), way, Part(new(light * 0.92f, light, light), part), paint);
        }
        for (var i = 0; i < sides * 2; i += 2)
        {
            sculpt.Face(first[i], first[i + 1], first[i + 2]);
            sculpt.Face(first[i + 1], first[i + 3], first[i + 2]);
        }
    }

    private static void Ring(Sculpt sculpt, (float High, float Wide, float Deep, float Light) low, (float High, float Wide, float Deep, float Light) high)
    {
        const int sides = 10;
        var points = new int[(sides + 1) * 2];
        for (var i = 0; i <= sides; i++)
        {
            var (x, z) = (Mathf.Cos(Mathf.Tau * i / sides), Mathf.Sin(Mathf.Tau * i / sides));
            var way = new Vector3(x, 0.15f, z);
            var fold = i % 2 == 0 ? 1 : 0.93f;
            points[i * 2] = sculpt.Add(new(x * low.Wide, low.High, z * low.Deep), way, new(low.Light * fold, 0, 0, 0), Cloth);
            points[(i * 2) + 1] = sculpt.Add(new(x * high.Wide, high.High, z * high.Deep), way, new(high.Light * fold, 0, 0, 0), Cloth);
        }
        for (var i = 0; i < sides * 2; i += 2)
        {
            sculpt.Face(points[i], points[i + 1], points[i + 2]);
            sculpt.Face(points[i + 1], points[i + 3], points[i + 2]);
        }
    }

    private static void Band(Sculpt sculpt, float low, float high, float wide, float deep, Color color)
    {
        const int sides = 10;
        var points = new int[(sides + 1) * 2];
        for (var i = 0; i <= sides; i++)
        {
            var (x, z) = (Mathf.Cos(Mathf.Tau * i / sides), Mathf.Sin(Mathf.Tau * i / sides));
            points[i * 2] = sculpt.Add(new(x * wide, low, z * deep), new(x, 0, z), Part(color, 0), Own);
            points[(i * 2) + 1] = sculpt.Add(new(x * wide, high, z * deep), new(x, 0, z), Part(color, 0), Own);
        }
        for (var i = 0; i < sides * 2; i += 2)
        {
            sculpt.Face(points[i], points[i + 1], points[i + 2]);
            sculpt.Face(points[i + 1], points[i + 3], points[i + 2]);
        }
    }
}
