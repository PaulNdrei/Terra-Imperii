using Godot;
using Terra.Game.Buildings;
using Terra.Game.Land;
using Terra.Game.People;
using Terra.Play.Work;
using Terra.Sim.Actions;
using Terra.Sim.Buildings;

namespace Terra.Game.Play;

/// <summary>Where a tool hits, and where a body stands for it. The animation says where the edge is at the hit.</summary>
internal sealed class Strokes(LandView land, Crowd crowd)
{
    private const float UsualHeight = 1.7f;
    private const int PlacesOnSide = 5;
    private const float Outside = 0.6f;

    // A door or a yard is a hole in the wall. Nobody hits the things behind it.
    private const float Hole = 0.4f;
    private const float Farthest = 2.2f;

    // Two people who swing a pick beside each other.
    private const float Elbows = 1.3f;

    // At the eyes, the rock would hide the head of the own pick, so only its point goes in.
    private const float PickInView = 0.16f;

    // The places on the walls of a building where a tool can hit, with the front to the wall. A number is the same place
    // for both views, and a place with nothing to hit is null.
    private readonly Dictionary<(string Model, Move, bool), Transform3D?[]> _walls = [];

    // The place that each builder has now, so that two of them never stand in each other.
    private readonly Dictionary<int, (int Site, int Place)> _builders = [];

    /// <summary>The place to stand to cut this tree, or null when the action hits nothing round.</summary>
    /// <param name="act">The action of the person.</param>
    /// <param name="from">The body comes from this side.</param>
    /// <param name="height">The height of the body.</param>
    /// <param name="isAtEyes">The camera is at the eyes, so the arms are a little farther before the body.</param>
    /// <param name="hasStone">The person has no axe, and hits with a stone in the hand.</param>
    public Stance? For(Act act, Vector2 from, float height, bool isAtEyes, bool hasStone)
    {
        if (act.Deed != Deed.Chop || land.TreeOf(act.Target) is not { } tree)
        {
            return null;
        }
        var (edge, cut) = crowd.Hit(hasStone ? Move.Hammer : Move.Chop, height, isAtEyes, hasStone);
        var (middle, radius) = tree.TrunkAt(edge.Y);
        return Stance.At(Plain(from), Plain(middle), radius, new(edge.X, edge.Z), new(cut.X, cut.Z));
    }

    /// <summary>The place in a building where the tool of this worker meets the wall or the rock.</summary>
    /// <param name="view">The building.</param>
    /// <param name="motion">The work.</param>
    /// <param name="worker">The number of the worker between the others, or of the person for a hammer.</param>
    /// <param name="site">The number of the building.</param>
    /// <param name="height">The height of the body.</param>
    /// <param name="isAtEyes">The camera is at the eyes.</param>
    public Transform3D At(BuildingView view, Move motion, int worker, int site, float height, bool isAtEyes)
    {
        var model = view.Model.Name;
        if (!_walls.TryGetValue((model, motion, isAtEyes), out var walls))
        {
            var high = crowd.Hit(motion, UsualHeight, isAtEyes).Edge.Y;
            _walls[(model, motion, isAtEyes)] = walls = motion == Move.Hammer ? Walls(view.Model, high) : Rocks(view.Model, high);
        }

        var wall = walls[motion == Move.Hammer ? PlaceOf(worker, site, walls, !view.IsReady && !view.IsDown) : worker % walls.Length]!.Value;
        return Before(wall, motion, height, isAtEyes);
    }

    /// <summary>The place on a bridge where the hammer of this person meets a post or a board, and the motion for it.</summary>
    public (Transform3D Place, Move Motion) At(BridgeView bridge, int person, int site, float height, bool isAtEyes)
    {
        if (!_builders.TryGetValue(person, out var own) || own.Site != site)
        {
            var free = Enumerable.Range(0, Construction.MostBuilders).FirstOrDefault(i => !_builders.Any(other => other.Key != person && other.Value == (site, i)));
            _builders[person] = own = (site, free);
        }
        var (place, isBoard) = bridge.Work(own.Place);

        // A board lies at the feet, so the hammer comes down as a hoe does.
        var motion = isBoard ? Move.Hoe : Move.Hammer;
        return (Before(place, motion, height, isAtEyes), motion);
    }

    // The place of a body whose tool hits this wall. The Z of the wall goes into it.
    private Transform3D Before(Transform3D wall, Move motion, float height, bool isAtEyes)
    {
        var edge = crowd.Hit(motion, height, isAtEyes).Edge;
        var back = isAtEyes && motion == Move.DigStone ? PickInView : 0;
        return wall * new Transform3D(Basis.Identity, new(-edge.X, 0, Stance.Bite - edge.Z - back));
    }

    /// <summary>This person does not build now, so another one can have the place.</summary>
    public void Leave(int person) => _builders.Remove(person);

    /// <summary>The place of the edge at a hit of this body.</summary>
    public Vector3 Edge(Move motion, Vector3 feet, float direction, float height, bool isAtEyes, bool hasStone)
    {
        var edge = crowd.Hit(motion, height, isAtEyes, hasStone).Edge;
        return feet + new Vector3(edge.X, edge.Y, edge.Z).Rotated(Vector3.Up, direction);
    }

    private int PlaceOf(int person, int site, Transform3D?[] places, bool isSite)
    {
        if (_builders.TryGetValue(person, out var own) && own.Site == site && own.Place < places.Length && places[own.Place] is not null)
        {
            return own.Place;
        }

        // Steps of the golden ratio: the builders spread around the house. Then the next free place.
        var first = (int)(person * 0.618034 % 1 * places.Length);
        var open = Enumerable.Range(first, places.Length).Select(i => i % places.Length).Where(i => places[i] is not null).ToArray();

        // The goods of a site lie at its front, and that side is the first one.
        open = isSite && open.Any(i => i >= PlacesOnSide) ? [.. open.Where(i => i >= PlacesOnSide)] : open;
        var place = open.FirstOrDefault(i => !_builders.Any(other => other.Key != person && other.Value == (site, i)), open[0]);
        _builders[person] = (site, place);
        return place;
    }

    private static System.Numerics.Vector2 Plain(Vector2 v) => new(v.X, v.Y);

    // The builders stand around the walls.
    private static Transform3D?[] Walls(BuildingModel model, float high)
    {
        var (ground, places) = (model.Ground.Grow(Outside), new List<Transform3D?>());
        foreach (var way in (Vector3[])[Vector3.Forward, Vector3.Left, Vector3.Back, Vector3.Right])
        {
            var side = new Vector3(-way.Z, 0, way.X);
            var middle = new Vector3(ground.GetCenter().X, high, ground.GetCenter().Y) - (way * (way.X == 0 ? ground.Size.Y : ground.Size.X) / 2);
            var wide = way.X == 0 ? ground.Size.X : ground.Size.Y;
            var hits = Enumerable.Range(0, PlacesOnSide)
                .Select(i => middle + (side * wide * (((i + 0.5f) / PlacesOnSide) - 0.5f)))
                .Select(from => (From: from, Far: model.FarTo(from, way) ?? float.MaxValue)).ToArray();
            var nearest = hits.Min(hit => hit.Far);
            places.AddRange(hits.Select(hit => hit.Far < Farthest + Outside && hit.Far < nearest + Hole
                ? Facing(way, (hit.From + (way * hit.Far)) with { Y = 0.03f })
                : (Transform3D?)null));
        }
        return places.Any(place => place is not null) ? [.. places] : [Facing(Vector3.Forward, new(model.Ground.GetCenter().X, 0.03f, model.Ground.End.Y))];
    }

    // The model says where the workers of a quarry stand. The rock before them can be nearer or farther, and there is
    // room for more people beside them.
    private static Transform3D?[] Rocks(BuildingModel model, float high)
    {
        var places = new List<Transform3D>();
        var marks = model.Markers.Where(marker => marker.Key.StartsWith("Work", StringComparison.Ordinal)).OrderBy(marker => marker.Key)
            .Select(marker => marker.Value.Orthonormalized()).ToArray();
        foreach (var aside in (float[])[0, Elbows, -Elbows])
        {
            foreach (var spot in marks.Select(mark => mark.TranslatedLocal(new(aside, 0, 0))))
            {
                var isOpen = !(model.FarTo(spot.Origin + (Vector3.Up * UsualHeight), Vector3.Down) < UsualHeight - 0.3f);
                if (isOpen && model.FarTo(spot.Origin + (Vector3.Up * high), spot.Basis.Z) is { } far and < Farthest
                    && places.All(place => place.Origin.DistanceTo(spot.TranslatedLocal(new(0, 0, far)).Origin) > Elbows * 0.8f))
                {
                    places.Add(spot.TranslatedLocal(new(0, 0, far)));
                }
            }
        }
        return places.Count > 0 ? [.. places.Select(place => (Transform3D?)place)] : [model.Work(0).Orthonormalized()];
    }

    private static Transform3D Facing(Vector3 way, Vector3 at) => new(new Basis(Vector3.Up, Mathf.Atan2(way.X, way.Z)), at);
}
