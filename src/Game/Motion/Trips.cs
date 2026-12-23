using Godot;
using Terra.Game.Camera;
using Terra.Game.Land;
using Terra.Sim.Buildings;

namespace Terra.Game.Motion;

/// <summary>What the search does with a picture.</summary>
internal enum Look
{
    /// <summary>The camera came to a new place, and roofs and shadows need a moment.</summary>
    Wait,

    /// <summary>The camera travels: look for jumps.</summary>
    Travel,

    /// <summary>The camera moves less than one pixel: look for flicker.</summary>
    Hold,
}

/// <summary>One picture of a trip.</summary>
/// <param name="Look">What to look for.</param>
/// <param name="View">The view of the city camera, or the place and the sides of the eyes of a person (`Zoom` is then 0).</param>
/// <param name="Aside">How far the camera goes to its right, in pixels.</param>
/// <param name="IsClosed">All roofs stay closed, as for a person who walks.</param>
internal readonly record struct Shot(Look Look, CameraView View, float Aside = 0, bool IsClosed = false);

/// <summary>
/// The camera trips of `bun run motion`. Each step is small, so that a thing that jumps is different from a thing that
/// only moves. Between the steps, the camera holds and moves by parts of a pixel.
/// </summary>
internal sealed class Trips(LandView land, Vector2 village, IReadOnlyList<(BuildingType Type, Vector3 Place)> buildings)
{
    public const float CityLens = 42;
    public const float EyeLens = 62;

    // The people walk to their places first, also when the rules stand still.
    private const int FirstWait = 150;
    private const int HoldPictures = Strips.Pictures;
    private const float HoldStep = 0.05f;
    private const float PixelsForStep = 1.6f;
    private const float WalkStep = 0.015f;

    /// <summary>At the eyes, a nearer thing passes faster than the search can follow, so a jump there means nothing.</summary>
    public const float NearestAtEyes = 6;

    public static readonly IReadOnlyList<string> Names =
        ["wheel-town", "wheel-forest", "pan-far", "pan-middle", "pan-near", "turn", "walk-town", "walk-forest"];

    /// <param name="name">One of the names.</param>
    /// <param name="only">For `turn`, the name of one building type, or null for all.</param>
    public IEnumerable<Shot> Of(string name, string? only) => name switch
    {
        "wheel-town" => Wheel(village),
        "wheel-forest" => Wheel(DeepForest()),
        "pan-far" => Pan(330, 48),
        "pan-middle" => Pan(90, 38),
        "pan-near" => Pan(24, 28),
        "turn" => buildings.DistinctBy(building => building.Type)
            .Where(building => only is null || building.Type.ToString().Equals(only, StringComparison.OrdinalIgnoreCase))
            .SelectMany((building, i) => Turn(new(building.Place.X, building.Place.Z), i == 0)),
        "walk-town" => Walk(village + new Vector2(-22, 5), Vector2.Right),
        "walk-forest" => Walk(DeepForest() + new Vector2(-16, 0), Vector2.Right),
        _ => throw new ArgumentException($"There is no trip \"{name}\". Choose from: {string.Join(", ", Names)}."),
    };

    // From the farthest view to the nearest one, with the same part of the way in each step.
    private static IEnumerable<Shot> Wheel(Vector2 at)
    {
        const int steps = 1000;
        return Journey(steps, 25, i => new(at.X, at.Y, 880 * Mathf.Pow(5f / 880, i / (float)steps), 0.5f, 0.75f));
    }

    private IEnumerable<Shot> Pan(float zoom, float tilt)
    {
        const int steps = 800;
        var step = PixelsForStep * zoom / Focal(CityLens);
        var first = village.X - (step * steps / 2);
        return Journey(steps, 40, i => new(first + (i * step), village.Y, zoom, 0.35f, Mathf.DegToRad(tilt)));
    }

    // Eight sides of a building, from near with an open roof, from near with a closed roof, and from the middle.
    private static IEnumerable<Shot> Turn(Vector2 at, bool isFirst)
    {
        const int sides = 8;
        foreach (var (zoom, closed) in new[] { (17f, false), (17f, true), (50f, true) })
        {
            for (var side = 0; side < sides; side++)
            {
                // A roof needs eleven pictures to open or to close.
                var wait = isFirst && side == 0 ? FirstWait : side == 0 || !closed ? 13 : 2;
                CameraView view = new(at.X, at.Y, zoom, (Mathf.Tau * side / sides) + 0.25f, side % 2 == 0 ? 0.3f : 0.62f);
                for (var i = 0; i < wait; i++)
                {
                    yield return new(Look.Wait, view, 0, closed);
                }
                foreach (var shot in Hold(view, closed))
                {
                    yield return shot;
                }
            }
        }
    }

    // At the height of the eyes, straight ahead. The step is short, because near things pass quickly.
    private static IEnumerable<Shot> Walk(Vector2 from, Vector2 way) =>
        Journey(1100, 50, i => new(from.X + (way.X * i * WalkStep), from.Y + (way.Y * i * WalkStep), 0, Mathf.Atan2(-way.X, -way.Y), 0.04f), true);

    private static IEnumerable<Shot> Journey(int steps, int stepsBetweenHolds, Func<int, CameraView> at, bool isClosed = false)
    {
        for (var i = 0; i < FirstWait; i++)
        {
            yield return new(Look.Wait, at(0), 0, isClosed);
        }
        for (var i = 0; i <= steps; i++)
        {
            yield return new(Look.Travel, at(i), 0, isClosed);
            if (i % stepsBetweenHolds == 0)
            {
                foreach (var shot in Hold(at(i), isClosed))
                {
                    yield return shot;
                }
            }
        }
    }

    private static IEnumerable<Shot> Hold(CameraView view, bool isClosed) =>
        Enumerable.Range(0, HoldPictures).Select(i => new Shot(Look.Hold, view, i * HoldStep, isClosed));

    /// <summary>The distance from the eye where one metre has the length of one pixel.</summary>
    public static float Focal(float lens) => DisplayServer.WindowGetSize().Y / 2f / Mathf.Tan(Mathf.DegToRad(lens / 2));

    // The tree with the most other trees around it, near enough to the village to be in the land of the game.
    private Vector2 DeepForest()
    {
        const float around = 28;
        var trees = land.Trees.Select(tree => new Vector2(tree.X, tree.Z))
            .Where(tree => tree.DistanceTo(village) is > 60 and < 450).ToList();
        return trees.Where((_, i) => i % 7 == 0).MaxBy(tree => trees.Count(other => other.DistanceSquaredTo(tree) < around * around));
    }
}
