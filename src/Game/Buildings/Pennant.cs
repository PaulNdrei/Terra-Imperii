using Godot;
using Terra.Game.Land;

namespace Terra.Game.Buildings;

/// <summary>The sign of a building of another city: a blue pennant on a tall pole beside the house.</summary>
internal static class Pennant
{
    public static readonly Color Cloth = new("2f6fb0");
    private static readonly Color Stripe = new("f2ead6");
    private static readonly Color Wood = new("7a5836");
    private static readonly Color Bronze = new("d9a748");
    private const float Over = 3.4f;
    private const float Long = 2.7f;
    private const float High = 1.5f;
    private const int Folds = 7;

    /// <param name="ground">The ground of the building.</param>
    /// <param name="roof">The height of its roof.</param>
    public static ArrayMesh At(Rect2 ground, float roof)
    {
        var sculpt = new Sculpt();
        var foot = new Vector3(ground.End.X - 0.2f, -0.6f, ground.Position.Y + 0.2f);
        var top = foot with { Y = roof + Over };
        sculpt.Tube(foot, top, 0.10f, 0.07f, 6, Wood, Wood.Lightened(0.1f));
        sculpt.Tube(top, top + (Vector3.Up * 0.35f), 0.13f, 0.02f, 6, Bronze, Bronze);

        // Two sides, so that the light is right from each side. The end has a cut, as an old flag of a rider.
        foreach (var side in (float[])[1, -1])
        {
            foreach (var (from, to, color) in ((float, float, Color)[])[(0, 0.38f, Cloth), (0.38f, 0.62f, Stripe), (0.62f, 1, Cloth)])
            {
                Band(sculpt, top, side, from, to, color);
            }
        }
        return sculpt.Build();
    }

    private static void Band(Sculpt sculpt, Vector3 top, float side, float from, float to, Color color)
    {
        var points = new int[2, Folds + 1];
        for (var i = 0; i <= Folds; i++)
        {
            var part = (float)i / Folds;
            for (var edge = 0; edge < 2; edge++)
            {
                var low = edge == 0 ? from : to;
                var cut = 1 - (0.28f * part * (1 - Mathf.Abs((low * 2) - 1)));
                var wave = Mathf.Sin(part * 5.2f) * 0.16f * part;
                var at = top + new Vector3(part * Long * cut, -0.15f - (low * High) - (part * part * 0.18f), wave + (side * 0.012f));
                points[edge, i] = sculpt.Add(at, new Vector3(-Mathf.Cos(part * 5.2f) * 0.35f, 0.15f, 1) * side, color.Darkened(0.10f * (0.5f + (0.5f * Mathf.Sin(part * 5.2f)))) with { A = 0 });
            }
        }
        for (var i = 0; i < Folds; i++)
        {
            sculpt.Face(points[0, i], points[0, i + 1], points[1, i]);
            sculpt.Face(points[0, i + 1], points[1, i + 1], points[1, i]);
        }
    }
}
