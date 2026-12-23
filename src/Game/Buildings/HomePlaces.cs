using Godot;
using Terra.Sim.Buildings;

namespace Terra.Game.Buildings;

/// <summary>
/// Where the people of a home sleep and sit. A model has two beds, so two people share each one, and the others lie on
/// a mat on the floor. The numbers are metres of the model: to the right, up, and to the front.
/// </summary>
internal static class HomePlaces
{
    private const int InOneBed = 2;
    private const float BedHalf = 0.25f;

    private static readonly float ToFire = Mathf.Pi;

    /// <summary>The place of a sleeper. The body lies on its back, with the feet to the front of the place.</summary>
    public static Transform3D Bed(BuildingModel model, BuildingType type, int number)
    {
        var (high, floor) = type == BuildingType.BrickHouse
            ? (0.47f, (Transform3D[])[At(2.15f, 0.14f, 0.15f, Mathf.Pi / 2), At(2.15f, 0.14f, 0.8f, Mathf.Pi / 2)])
            : (0.14f, [At(0, 0.05f, 0.85f, Mathf.Pi / 2)]);
        var bed = number / InOneBed;
        if (bed >= 2)
        {
            return model.Fit * floor[(number - (2 * InOneBed)) % floor.Length];
        }
        return model.Marker($"Bed{bed + 1}") * new Transform3D(Basis.Identity, new(number % InOneBed == 0 ? -BedHalf : BedHalf, high, 0));
    }

    /// <summary>A stool or a bench, or null when all are taken.</summary>
    public static Transform3D? Seat(BuildingModel model, BuildingType type, int number)
    {
        Transform3D[] seats = type == BuildingType.BrickHouse
            ? [At(-2.4f, 0.12f, 0.68f, ToFire), At(-1.6f, 0.12f, 0.68f, ToFire), At(-2.4f, 0.12f, -0.68f, 0), At(-1.6f, 0.12f, -0.68f, 0)]
            : [At(-0.9f, 0.05f, 1.35f, ToFire - 0.55f), At(1.05f, 0.05f, 1.3f, ToFire + 0.65f)];
        return number < seats.Length ? model.Fit * seats[number] : null;
    }

    private static Transform3D At(float right, float up, float front, float turn) => new(new Basis(Vector3.Up, turn), new(right, up, front));
}
