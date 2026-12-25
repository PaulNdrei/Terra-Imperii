using System.Diagnostics.CodeAnalysis;
using Godot;
using Terra.Game.Buildings;
using Terra.Game.Land;
using Terra.Game.Play;
using Terra.Play.Pets;
using Flat = System.Numerics.Vector2;
using Spot = Terra.Play.Pets.Spot;
using Plain = System.Numerics.Vector3;

namespace Terra.Game.Pets;

/// <summary>
/// The ways of the pets through the buildings: from the door to the fire, and up to the walls and the roofs. It reads the
/// triangles of each model once, and the work goes on beside the picture.
/// </summary>
internal sealed class PetHouses(CityView city, LandView land)
{
    // Metres. A pet keeps this much air to the things around a house.
    private const float Air = 0.25f;
    private const float FromFire = 0.85f;

    // A cat also lies on the walls of the houses beside its own.
    private const float Beside = 26;
    private const int Houses = 4;

    private readonly Dictionary<string, Task<Ways>> _ways = [];
    private readonly Dictionary<int, PetHouse> _known = [];
    private long _revision = -1;

    /// <summary>Something of the building is at this place.</summary>
    public bool IsWall(int building, Flat at)
    {
        if (!city.Views.TryGetValue(building, out var view))
        {
            return true;
        }
        var place = view.Transform.AffineInverse() * new Vector3(at.X, view.Position.Y, at.Y);
        return view.Model.Ground.Grow(Air).HasPoint(new(place.X, place.Z));
    }

    /// <summary>The home of a pet, or null while it is not ready.</summary>
    public PetHouse? Of(int id, PetGround ground, bool climbs)
    {
        if (_revision != ground.Revision)
        {
            _revision = ground.Revision;
            _known.Clear();
        }
        if (_known.TryGetValue(id, out var known))
        {
            return known;
        }
        if (!city.Views.TryGetValue(id, out var view) || !view.IsWhole || !IsReady(view, out var ways))
        {
            return null;
        }
        var entrance = view.Building.Entrance.Center;
        var outside = On(new(entrance.X / 1000f, entrance.Z / 1000f));
        var turned = view.Transform;
        List<Spot> way = [.. ways.In.Select(place => World(turned, place))];
        List<Perch> perches = [];
        if (climbs)
        {
            // The walls of a neighbor that is not ready yet come later, when something new stands there.
            foreach (var (wall, near) in city.Views.Where(other => other.Value.IsWhole && other.Value.IsForeign == view.IsForeign && other.Value.Position.DistanceTo(view.Position) < Beside)
                .OrderBy(other => other.Value.Position.DistanceTo(view.Position)).Take(Houses))
            {
                if (!IsReady(near, out var its))
                {
                    return null;
                }
                perches.AddRange(its.Up.Select(perch => World(near.Transform, perch, wall)).Where(perch => ground.IsFree(perch.Start.Flat)));
            }
        }
        return _known[id] = new(id, outside, way, perches);
    }

    private bool IsReady(BuildingView view, [NotNullWhen(true)] out Ways? ways)
    {
        ways = null;
        var model = view.Model;
        if (!_ways.TryGetValue(model.Name, out var task))
        {
            // Only this thread reads the triangles.
            Vector3[] body = FacesOf(model, "Body"), inside = FacesOf(model, "Interior"), roof = FacesOf(model, "Roof");
            var door = model.Places["Door"].Origin;
            var fire = model.Places.TryGet("Smoke", out var smoke) ? smoke.Value.Origin : door;
            _ways[model.Name] = task = Task.Run(() => new Ways(WayIn([.. body, .. inside], door, fire), new ClimbMap([.. body.Select(Of)], [.. roof.Select(Of)]).Perches));
        }
        if (task.IsCompletedSuccessfully)
        {
            ways = task.Result;
        }
        return ways is not null;
    }

    private static Vector3[] FacesOf(BuildingModel model, string part) => [.. (model.Part(part)?.GetFaces() ?? []).Select(corner => model.Fit * corner)];

    // To a free place beside the fire. A house with no fire has its place behind the door.
    private static List<Plain> WayIn(Vector3[] corners, Vector3 door, Vector3 fire)
    {
        var rooms = new Indoors(corners, door);
        var (start, middle) = (new Vector2(door.X, door.Z), new Vector2(fire.X, fire.Z));
        var goal = Enumerable.Range(0, 12).Select(i => middle + (Vector2.Right.Rotated(i * Mathf.Tau / 12) * FromFire))
            .Where(rooms.IsFree).OrderBy(place => place.DistanceTo(start)).Cast<Vector2?>().FirstOrDefault() ?? start;
        return [new(start.X, rooms.Floor(start), start.Y), .. rooms.Route(start, goal).Select(place => new Plain(place.X, rooms.Floor(place), place.Y))];
    }

    private static Spot World(Transform3D site, Plain place) => new(Of(site * new Vector3(place.X, place.Y, place.Z)), true);

    private Perch World(Transform3D site, Perch perch, int building)
    {
        var start = site * new Vector3(perch.Start.At.X, 0, perch.Start.At.Z);
        var side = site.Basis * new Vector3(perch.Side.X, 0, perch.Side.Y);
        return new(On(new(start.X, start.Z)), [.. perch.Up.Select(spot => World(site, spot.At) with { Jump = spot.Jump })], new(side.X, side.Z), building);
    }

    private Spot On(Flat at) => new(new(at.X, land.FloorAt(at.X, at.Y), at.Y));

    private static Plain Of(Vector3 v) => new(v.X, v.Y, v.Z);

    private sealed record Ways(IReadOnlyList<Plain> In, IReadOnlyList<Perch> Up);
}
