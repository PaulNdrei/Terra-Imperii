using Godot;
using Terra.Game.Land;
using Terra.Play.Cities;

namespace Terra.Game.Buildings;

/// <summary>The sign of a building of another city: its flag on a tall pole beside the house.</summary>
internal static class Pennant
{
    private static readonly Color Light = new("f2ead6");
    private static readonly Color Wood = new("7a5836");
    private static readonly Color Bronze = new("d9a748");
    private const float Over = 3.4f;
    private const float Long = 2.7f;
    private const float High = 1.5f;
    private const int Folds = 7;

    /// <param name="flag">The flag of the city.</param>
    /// <param name="ground">The ground of the building.</param>
    /// <param name="roof">The height of its roof.</param>
    public static ArrayMesh At(CityFlag flag, Rect2 ground, float roof)
    {
        var sculpt = new Sculpt();
        var foot = new Vector3(ground.End.X - 0.2f, -0.6f, ground.Position.Y + 0.2f);
        var top = foot with { Y = roof + Over };
        sculpt.Tube(foot, top, 0.10f, 0.07f, 6, Wood, Wood.Lightened(0.1f));
        sculpt.Tube(top, top + (Vector3.Up * 0.35f), 0.13f, 0.02f, 6, Bronze, Bronze);

        // Two sides, so that the light is right from each side. The columns also have the edges of the figure.
        foreach (var side in (float[])[1, -1])
        {
            foreach (var (from, to) in flag.Rows.Zip(flag.Rows.Skip(1)))
            {
                Band(sculpt, top, side, flag, (float)from, (float)to);
            }
        }
        return sculpt.Build();
    }

    // Each piece has its own points, so the edge of the figure is sharp.
    private static void Band(Sculpt sculpt, Vector3 top, float side, CityFlag flag, float from, float to)
    {
        double[] parts = [.. Enumerable.Range(0, Folds + 1).Select(i => (double)i / Folds).Concat(flag.Columns).Distinct().Order()];
        foreach (var (near, far) in parts.Zip(parts.Skip(1)))
        {
            var color = flag.IsLight((from + to) / 2, (near + far) / 2) ? Light : new Color(flag.Cloth);
            int Add(double along, float low)
            {
                var part = (float)along;
                var wave = part * 5.2f;
                var at = top + new Vector3(part * Long * (float)flag.Length(low), -0.15f - (low * High) - (part * part * 0.18f), (Mathf.Sin(wave) * 0.16f * part) + (side * 0.012f));
                return sculpt.Add(at, new Vector3(-Mathf.Cos(wave) * 0.35f, 0.15f, 1) * side, color.Darkened(0.10f * (0.5f + (0.5f * Mathf.Sin(wave)))) with { A = 0 });
            }
            var (a, b, c, d) = (Add(near, from), Add(far, from), Add(near, to), Add(far, to));
            sculpt.Face(a, b, c);
            sculpt.Face(b, d, c);
        }
    }
}
