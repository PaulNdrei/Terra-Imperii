using Godot;
using Terra.Game.Land;
using Terra.Sim.Goods;

namespace Terra.Game.Goods;

/// <summary>The arms as they lie on the ground, from code. Each one is flat, so that the next one can lie on it.</summary>
internal static class ArmMeshes
{
    private static readonly Color Ash = new("a9793f");
    private static readonly Color Iron = new("b9bec4");
    private static readonly Color Bronze = new("c08a3c");
    private static readonly Color Leather = new("7a4a2a");
    private static readonly Color Red = new("a83a2c");

    public static void Draw(Sculpt sculpt, Good good)
    {
        switch (good)
        {
            case Good.Spear:
                sculpt.Tube(new(-0.95f, 0.025f, 0), new(0.72f, 0.025f, 0), 0.02f, 0.02f, 6, Ash, Ash.Lightened(0.1f));
                sculpt.Tube(new(0.7f, 0.025f, 0), new(0.78f, 0.025f, 0), 0.022f, 0.024f, 6, Bronze, Bronze);
                sculpt.Tube(new(0.78f, 0.025f, 0), new(0.96f, 0.025f, 0), 0.024f, 0.003f, 4, Iron, Iron.Lightened(0.2f));
                break;
            case Good.Sword:
                sculpt.Tube(new(-0.12f, 0.025f, 0), new(0.36f, 0.025f, 0), 0.024f, 0.004f, 4, Iron, Iron.Lightened(0.2f));
                sculpt.Tube(new(-0.12f, 0.025f, -0.07f), new(-0.12f, 0.025f, 0.07f), 0.02f, 0.02f, 5, Bronze, Bronze);
                sculpt.Tube(new(-0.3f, 0.025f, 0), new(-0.12f, 0.025f, 0), 0.02f, 0.018f, 6, Leather, Leather.Lightened(0.1f));
                break;
            case Good.Sling:
                // Two cords and the pocket for the stone between them.
                sculpt.Tube(new(-0.16f, 0.015f, -0.1f), new(-0.03f, 0.015f, 0.04f), 0.01f, 0.014f, 5, Leather, Leather);
                sculpt.Tube(new(0.16f, 0.015f, -0.1f), new(0.03f, 0.015f, 0.04f), 0.01f, 0.014f, 5, Leather, Leather);
                sculpt.Tube(new(-0.04f, 0.02f, 0.05f), new(0.04f, 0.02f, 0.05f), 0.02f, 0.02f, 6, Leather.Darkened(0.2f), Leather);
                break;
            default:
                sculpt.Tube(Vector3.Zero, new(0, 0.05f, 0), 0.33f, 0.31f, 14, Bronze.Darkened(0.1f), Bronze);
                GoodMeshes.Disc(sculpt, new(0, 0.05f, 0), Vector3.Up, 0.31f, 14, Red, Red.Lightened(0.1f));
                sculpt.Tube(new(0, 0.05f, 0), new(0, 0.075f, 0), 0.07f, 0.03f, 10, Bronze, Bronze.Lightened(0.15f));
                break;
        }
    }
}
