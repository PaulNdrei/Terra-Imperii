using Godot;
using Terra.Game.Buildings;
using Terra.Game.Land;

namespace Terra.Game.Goods;

/// <summary>
/// The tools of the hands, from code. The hand holds each tool at zero, and the handle goes up. The alpha of the colors is
/// the mark, which tells the shader of the people that the tool is a part of the arm.
/// </summary>
internal static class Tools
{
    private static readonly Color Handle = new("a87545");
    private static readonly Color Iron = new("8d949c");

    public static void Axe(Sculpt sculpt, Transform3D at, float mark = 1)
    {
        Stick(sculpt, at, 0.78f, mark);
        Blade(sculpt, at, mark, [new(0.02f, 0.7f, 0), new(0.24f, 0.8f, 0), new(0.27f, 0.68f, 0), new(0.24f, 0.55f, 0), new(0.02f, 0.62f, 0)]);
    }

    public static void Pick(Sculpt sculpt, Transform3D at, float mark = 1)
    {
        Stick(sculpt, at, 0.8f, mark);
        Blade(sculpt, at, mark, [new(0, 0.82f, 0), new(0.3f, 0.7f, 0), new(0.02f, 0.72f, 0)]);
        Blade(sculpt, at, mark, [new(0, 0.82f, 0), new(-0.3f, 0.7f, 0), new(-0.02f, 0.72f, 0)]);
    }

    public static void Sickle(Sculpt sculpt, Transform3D at, float mark = 1)
    {
        Stick(sculpt, at, 0.24f, mark);
        Vector3[] outer = [new(0, 0.24f, 0), new(0.18f, 0.34f, 0), new(0.24f, 0.5f, 0), new(0.14f, 0.64f, 0)];
        Vector3[] inner = [new(0.03f, 0.29f, 0), new(0.13f, 0.38f, 0), new(0.18f, 0.5f, 0), new(0.14f, 0.64f, 0)];
        for (var i = 0; i < 3; i++)
        {
            Blade(sculpt, at, mark, [outer[i], outer[i + 1], inner[i + 1], inner[i]]);
        }
    }

    public static void Hammer(Sculpt sculpt, Transform3D at, float mark = 1)
    {
        Stick(sculpt, at, 0.4f, mark);
        sculpt.Tube(at * new Vector3(-0.1f, 0.38f, 0), at * new Vector3(0.12f, 0.38f, 0), 0.05f, 0.05f, 6, new(Iron, mark), new(Iron.Lightened(0.2f), mark));
        GoodMeshes.Disc(sculpt, at * new Vector3(0.12f, 0.38f, 0), at.Basis.X.Normalized(), 0.05f, 6, new(Iron.Lightened(0.3f), mark), new(Iron, mark));
    }

    private static void Stick(Sculpt sculpt, Transform3D at, float length, float mark) =>
        sculpt.Tube(at * new Vector3(0, -0.12f, 0), at * new Vector3(0, length, 0), 0.022f, 0.026f, 5, new(Handle.Darkened(0.2f), mark), new(Handle, mark));

    // A flat piece of iron with two sides.
    private static void Blade(Sculpt sculpt, Transform3D at, float mark, Vector3[] outline)
    {
        foreach (var side in (float[])[-1, 1])
        {
            var way = at.Basis * new Vector3(0, 0, side);
            var ring = outline.Select(point => sculpt.Add(at * (point + new Vector3(0, 0, side * 0.012f)), way, new(point.X > 0.2f ? Iron.Lightened(0.35f) : Iron, mark))).ToArray();
            for (var i = 1; i < ring.Length - 1; i++)
            {
                sculpt.Face(ring[0], ring[i], ring[i + 1]);
            }
        }
    }
}
