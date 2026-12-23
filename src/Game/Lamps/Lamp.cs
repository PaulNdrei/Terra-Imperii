using Godot;

namespace Terra.Game.Lamps;

public enum LampKind
{
    /// <summary>A lit window. It is a flat piece of light with a size and a direction.</summary>
    Window,

    /// <summary>A small oil flame.</summary>
    Oil,

    /// <summary>An open fire. It gives the most light, and it moves the most.</summary>
    Fire,
}

/// <summary>
/// A place that gives light at night. `Place` holds the middle and the direction: a window looks to its +Z. `Size` is
/// the width and the height of a window, or the height of a flame, in metres. `Reach` is how far the light goes over the
/// ground, and `Flicker` goes from 0 to 1.
/// </summary>
public readonly record struct Lamp(LampKind Kind, Transform3D Place, Vector2 Size, Color Color, float Strength, float Reach, float Flicker)
{
    private static readonly Color OfWindow = new("ffb14e");
    private static readonly Color OfOil = new("ffa544");
    private static readonly Color OfFire = new("ff8530");

    public static Lamp Window(Transform3D place, Vector2 size) => new(LampKind.Window, place, size, OfWindow, 0.75f, 6, 0.12f);

    public static Lamp Oil(Vector3 place) => new(LampKind.Oil, new(Basis.Identity, place), Vector2.One * 0.16f, OfOil, 1, 8.5f, 0.35f);

    public static Lamp Fire(Vector3 place) => new(LampKind.Fire, new(Basis.Identity, place), Vector2.One * 0.75f, OfFire, 1.5f, 15, 0.8f);

    /// <summary>
    /// The lamps of a building: one in each window, and an oil lamp beside the door. `markers` are the markers of its
    /// model, and `building` is its place in the world.
    /// </summary>
    public static IEnumerable<Lamp> OfBuilding(IEnumerable<KeyValuePair<string, Transform3D>> markers, Transform3D building)
    {
        foreach (var (name, marker) in markers)
        {
            var place = building * marker;
            if (name.StartsWith("Window", StringComparison.Ordinal))
            {
                var hole = marker.Basis.Scale;
                yield return Window(new(place.Basis.Orthonormalized(), place.Origin), new(hole.X, hole.Y));
            }
            else if (name == "Door")
            {
                yield return Oil(place * new Vector3(0.95f, 2.0f, -0.55f));
            }
        }
    }

    /// <summary>A number from 0 to 1 that says when this lamp lights up in the evening. It stays the same for a place.</summary>
    internal float Turn
    {
        get
        {
            var any = Mathf.Abs(Mathf.Sin((Place.Origin.X * 12.9898f) + (Place.Origin.Z * 78.233f)) * 43758.547f);
            return any - Mathf.Floor(any);
        }
    }
}
