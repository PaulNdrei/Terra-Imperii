using Godot;
using Terra.Game.Buildings;
using Terra.Sim.Buildings;
using Terra.Sim.Terrain;

namespace Terra.Game.Play;

/// <summary>Where the camera of the body has room, and which roof opens for it.</summary>
internal sealed partial class DirectControl
{
    // The camera stays over the ground and out of the houses and the trunks.
    private bool IsFree(Vector3 eyes, Vector3 place) =>
        place.Y > land.SurfaceAt(place.X, place.Z) + CameraToGround
        && !land.TreeNear(new(place.X, place.Z), Trunk)
        && !goods.Hides(eyes, place)
        && !HidesBehindWell(place)
        && !HidesBehindRock(eyes, place)
        && !(BuildingAt(place.X, place.Z) is { } house && house.Id != _well.Id && place.Y < house.View.Position.Y + (house.View.Model.Height * 0.95f));

    // The roof of a well would hide a body beside it, so it opens. Who steps up to the well also gets a free view of it.
    private void LookAtTheWell()
    {
        var feet = new Vector2(_feet.X, _feet.Z);
        Vector2 To(BuildingView view) => new Vector2(view.Position.X, view.Position.Z) - feet;
        var (id, well) = play.City.Views.Where(item => item.Value is { IsReady: true, Building.Type: BuildingType.Well })
            .OrderBy(item => To(item.Value).LengthSquared()).FirstOrDefault(item => To(item.Value).Length() < NearWell);
        var isUp = well?.Building.Covers(new(Mathf.FloorToInt(feet.X / 2), Mathf.FloorToInt(feet.Y / 2))) == true;
        if (isUp && !_isAtWell)
        {
            _camera.Face(To(well!));
        }
        (_well, _isAtWell) = ((id, well), isUp);
    }

    // The posts and the beam of a well stand in one line. The camera must not touch them, but it can go through the rest.
    private bool HidesBehindWell(Vector3 place)
    {
        if (_well.View is not { } well)
        {
            return false;
        }
        var inside = well.Transform.AffineInverse() * place;
        return Mathf.Abs(inside.Z) < HalfBeam && well.Model.Ground.HasPoint(new(inside.X, inside.Z)) && inside.Y < well.Model.Height;
    }

    // A quarry has no room, but its rock is higher than a body.
    private bool HidesBehindRock(Vector3 eyes, Vector3 place)
    {
        var cell = new Cell(Mathf.FloorToInt(_feet.X / 2), Mathf.FloorToInt(_feet.Z / 2));
        if (play.City.Views.Values.FirstOrDefault(view => view.Building.Type == BuildingType.Quarry && view.Building.Covers(cell)) is not { } quarry)
        {
            return false;
        }
        var site = quarry.Transform.AffineInverse();
        var (from, to) = (site * eyes, site * place);
        return quarry.Model.FarTo(from, (to - from).Normalized()) < from.DistanceTo(to) + CameraToGround;
    }

    // A well has no walls, so the camera stays behind the body.
    private (int Id, BuildingView View)? HouseAt(float x, float z) =>
        BuildingAt(x, z) is { View.Building.Type: not BuildingType.Well } house ? house : null;

    // The place is between the walls of a house. The yard and a porch before the door are still outside.
    private (int Id, BuildingView View)? BuildingAt(float x, float z)
    {
        var cell = new Cell(Mathf.FloorToInt(x / 2), Mathf.FloorToInt(z / 2));
        foreach (var (id, view) in play.City.Views)
        {
            if (view.IsReady && view.Building.Covers(cell))
            {
                var place = view.Transform.AffineInverse() * new Vector3(x, view.Position.Y, z);
                return view.Model.Room.HasPoint(new(place.X, place.Z)) && place.Z < view.Model.Marker("Door").Origin.Z ? (id, view) : null;
            }
        }
        return null;
    }
}
