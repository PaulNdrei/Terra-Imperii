using Godot;

namespace Terra.Game.Land;

/// <summary>What the axe leaves in the ground, and the wood that shows where the trunk broke. Both fit the trunk of the tree.</summary>
internal static class StumpMeshes
{
    /// <summary>The height of the cut, for a tree of the normal size. The shader of a tree that falls has the same number.</summary>
    public const float Cut = 0.62f;

    private const int Sides = 11;

    // The alpha is small, so the shader sees wood and not a leaf.
    private static readonly Color Fresh = new("e0bb84", 0.02f);
    private static readonly Color Heart = new("b98a55", 0.02f);

    public static ArrayMesh Stump(TreeShape shape)
    {
        var sculpt = TreeMeshes.Shape(shape, 0).Below(Cut);
        Break(sculpt, shape, 1);
        return sculpt.Build();
    }

    /// <summary>The lower end of the trunk that falls.</summary>
    public static ArrayMesh Butt(TreeShape shape)
    {
        var sculpt = new Sculpt();
        Break(sculpt, shape, -1);
        return sculpt.Build();
    }

    // An axe takes the wood from the side, so the middle breaks last and is higher, with some splinters.
    private static void Break(Sculpt sculpt, TreeShape shape, int up)
    {
        var (aside, radius) = TreeMeshes.TrunkAt(shape, Cut);
        var middle = new Vector3(aside.X, Cut, aside.Y);
        float Any(int i, int layer) => SoftNoise.Hash(i % Sides, (int)shape, layer);
        Vector3 Ring(int i, float share, float high)
        {
            var turn = Mathf.Tau * i / Sides;
            return middle + new Vector3(Mathf.Cos(turn) * radius * share, high * up, Mathf.Sin(turn) * radius * share);
        }
        var side = Vector3.Up * up;
        for (var i = 0; i < Sides; i++)
        {
            Vector3 Mid(int at) => Ring(at, 0.5f, 0.07f + (Any(at, 170) * 0.09f));
            int Wood(Vector3 point, Color color) => sculpt.Add(point, side + ((point - middle) * 0.8f), color);
            var (a, b) = (Wood(Ring(i, 1.03f, -0.01f), Fresh.Darkened(0.12f)), Wood(Ring(i + 1, 1.03f, -0.01f), Fresh.Darkened(0.12f)));
            var (c, d) = (Wood(Mid(i), Fresh), Wood(Mid(i + 1), Fresh));
            sculpt.Face(a, b, c);
            sculpt.Face(b, d, c);
            sculpt.Face(c, d, Wood(middle + (side * 0.10f), Heart));
            if (i % 3 == 0)
            {
                var (from, to) = (Ring(i, 0.42f, 0.06f), Ring(i + 1, 0.42f, 0.06f));
                sculpt.Face(Wood(from, Heart), Wood(to, Heart), Wood(from.Lerp(to, 0.4f) + (side * (0.1f + (Any(i, 171) * 0.14f))), Fresh));
            }
        }
    }
}
