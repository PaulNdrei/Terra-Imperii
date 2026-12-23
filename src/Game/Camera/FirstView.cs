using Godot;
using Terra.Game.Land;

namespace Terra.Game.Camera;

/// <summary>Finds the most beautiful side to look at when a game starts, because each land is different.</summary>
internal static class FirstView
{
    private const float Zoom = 105;
    private const int Sides = 48;

    public static CameraView Of(LandView land, float x, float z)
    {
        var tilt = Mathf.DegToRad(17.5f);
        var best = Enumerable.Range(0, Sides)
            .Select(side => Mathf.Tau * side / Sides)
            .MaxBy(turn => Beauty(land, new(x, land.HeightAt(x, z), z), turn, tilt));
        return new(x, z, Zoom, best, tilt);
    }

    // It follows lines of sight over the ground. Water and open land count. A hill that hides the view, or trees in
    // front of the camera, count against the side.
    private static float Beauty(LandView land, Vector3 focus, float turn, float tilt)
    {
        var back = Basis.FromEuler(new Vector3(-tilt, turn, 0)).Z;
        var eye = focus + (back * Zoom);
        var score = 0f;
        for (var ray = -4; ray <= 4; ray++)
        {
            var way = -new Vector3(back.X, 0, back.Z).Normalized().Rotated(Vector3.Up, ray * 0.12f);
            var highest = -10f;
            var hill = -10f;
            for (var far = 40f; far < 900; far *= 1.06f)
            {
                var place = eye + (way * far);
                var rise = (land.SurfaceAt(place.X, place.Z) - eye.Y) / far;
                if (rise < highest)
                {
                    continue;
                }
                highest = rise;
                hill = far < 380 ? rise : hill;
                var isWater = land.SurfaceAt(place.X, place.Z) > land.HeightAt(place.X, place.Z);
                score += isWater ? far < 320 ? 2.2f : 1 : far > 200 ? 0.45f : 0.2f;
            }

            // A hill in the middle hides more than one at the side.
            score -= Mathf.Max(hill + 0.065f, 0) * 1500 * (1.25f - (Mathf.Abs(ray) * 0.22f));
        }

        // The sun is in the south-west. From the side, it gives each tree a warm face and a long shadow.
        var toSun = new Vector3(-0.47f, 0, 0.88f);
        score *= 1.2f - (0.5f * Mathf.Abs(back.Dot(toSun) - 0.15f));
        return score - (land.TreesInFront(new(eye.X, eye.Z), -new Vector2(back.X, back.Z).Normalized()) * 14);
    }
}
