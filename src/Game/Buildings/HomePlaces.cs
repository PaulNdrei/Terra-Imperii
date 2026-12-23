using Godot;

namespace Terra.Game.Buildings;

/// <summary>
/// Where the people of a home sleep and sit, and where its things are. Two people share each bed of the model, and the
/// others lie on a mat on the floor. The numbers are metres of the model: to the right, up, and to the front.
/// </summary>
internal static class HomePlaces
{
    private const int InOneBed = 2;
    private const float BedHalf = 0.25f;

    private static readonly float ToFire = Mathf.Pi;

    // One row for each model of a home. A new model without a row uses the one of the hut.
    private static readonly Dictionary<string, Plan> Plans = new()
    {
        ["hut"] = new(
            0.14f,
            [At(0, 0.05f, 0.85f, Mathf.Pi / 2)],
            [At(-0.9f, 0.05f, 1.35f, ToFire - 0.55f), At(1.05f, 0.05f, 1.3f, ToFire + 0.65f)]),
        ["brick-house"] = new(
            0.47f,
            [At(2.15f, 0.14f, 0.15f, Mathf.Pi / 2), At(2.15f, 0.14f, 0.8f, Mathf.Pi / 2)],
            [At(-2.4f, 0.12f, 0.68f, ToFire), At(-1.6f, 0.12f, 0.68f, ToFire), At(-2.4f, 0.12f, -0.68f, 0), At(-1.6f, 0.12f, -0.68f, 0)])
        {
            Pantry = new(-0.2f, 0.3f),

            // The fire is at one side of the kitchen.
            Smoke = new Vector3(-2.35f, 3.5f, -1.7f),
        },
        ["egypt/house"] = new(
            0.36f,
            [At(-0.9f, 0.1f, 1.95f, Mathf.Pi / 2)],
            [At(-1.45f, 0.08f, 2.35f, Mathf.Pi * 0.75f), At(1.25f, 0.08f, 1.5f, -Mathf.Pi / 2)])
        {
            // Between the table and the jars.
            Pantry = new(-0.48f, -0.3f),
            WoodBehind = -0.45f,

            // Over the hood for the wind, which is above the oven.
            Smoke = new Vector3(0.95f, 3.7f, -2.1f),
        },
        ["egypt/villa"] = new(
            0.36f,
            [],
            [At(-1.95f, 0.12f, -3.1f, Mathf.Pi / 2), At(1.95f, 0.12f, -3.1f, -Mathf.Pi / 2), At(-0.2f, 0.32f, -4.85f, 0)])
        {
            WoodBehind = -0.45f,

            // The people cook in the garden, under a mat.
            Smoke = new Vector3(5.6f, 2.4f, 4.3f),
        },
    };

    /// <summary>The place of a sleeper. The body lies on its back, with the feet to the front of the place.</summary>
    public static Transform3D Bed(BuildingModel model, int number)
    {
        var (plan, bed) = (Of(model), number / InOneBed);
        var beds = plan.Floor.Length > 0 ? Math.Min(2, model.Count("Bed")) : model.Count("Bed");
        if (bed >= beds && plan.Floor.Length > 0)
        {
            return model.Fit * plan.Floor[(number - (beds * InOneBed)) % plan.Floor.Length];
        }
        return model.Marker($"Bed{(bed % beds) + 1}") * new Transform3D(Basis.Identity, new(number % InOneBed == 0 ? -BedHalf : BedHalf, plan.BedHeight, 0));
    }

    /// <summary>A stool or a bench, or null when all are taken.</summary>
    public static Transform3D? Seat(BuildingModel model, int number)
    {
        var seats = Of(model).Seats;
        return number < seats.Length ? model.Fit * seats[number] : null;
    }

    /// <summary>How far the bread and the grain are from the place of the store: to the right and to the front.</summary>
    public static Vector2 Pantry(BuildingModel model) => Of(model).Pantry;

    /// <summary>
    /// The wood behind the house, from the edge of its ground to the front. Under a roof that hangs over the wall it is
    /// dry. A flat roof does not hang over, so there the wood stands outside.
    /// </summary>
    public static float WoodBehind(BuildingModel model) => Of(model).WoodBehind;

    /// <summary>Where the smoke of the fire comes out, on the site.</summary>
    public static Vector3 Smoke(BuildingModel model) =>
        Of(model).Smoke is { } place ? model.Fit * place : new Vector3(0, model.Height - 0.15f, 0);

    private static Plan Of(BuildingModel model) => Plans.GetValueOrDefault(model.Name, Plans["hut"]);

    private static Transform3D At(float right, float up, float front, float turn) => new(new Basis(Vector3.Up, turn), new(right, up, front));

    /// <param name="BedHeight">From the floor to the body on a bed.</param>
    /// <param name="Floor">The mats, for the people who have no bed.</param>
    /// <param name="Seats">The stools and benches, each with its front.</param>
    private sealed record Plan(float BedHeight, Transform3D[] Floor, Transform3D[] Seats)
    {
        public Vector2 Pantry { get; init; }

        public float WoodBehind { get; init; } = 0.35f;

        /// <summary>Null is the top of the roof: the smoke of a hut goes through the straw.</summary>
        public Vector3? Smoke { get; init; }
    }
}
