using Godot;
using Terra.Game.Buildings;

namespace Terra.Game.Play;

/// <summary>Says if a part of a building is between the eyes and a camera behind the body.</summary>
internal static class Obstacles
{
    /// <summary>The camera stays this far from each thing, in metres.</summary>
    public const float Room = 0.3f;

    private const float HalfBeam = 0.45f;

    public static bool Hides(BuildingView building, Vector3 eyes, Vector3 camera)
    {
        var site = building.Transform.AffineInverse();
        var (from, to) = (site * eyes, site * camera);
        return building.Model.FarTo(from, (to - from).Normalized()) < from.DistanceTo(to) + Room;
    }

    /// <summary>
    /// The posts and the beam of the Roman well stand in one line. The camera must not touch them, but it can go through
    /// the rest. Another well has high parts in all places.
    /// </summary>
    public static bool WellHides(BuildingView well, Vector3 eyes, Vector3 camera)
    {
        if (well.Model.Name != "well")
        {
            return Hides(well, eyes, camera);
        }
        var place = well.Transform.AffineInverse() * camera;
        return Mathf.Abs(place.Z) < HalfBeam && well.Model.Ground.HasPoint(new(place.X, place.Z)) && place.Y < well.Model.Height;
    }
}
