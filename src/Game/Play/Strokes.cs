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

    // The places on the walls of a building where a tool can hit, with the front to the wall.
    private readonly Dictionary<(BuildingType, Move, bool), Transform3D[]> _walls = [];

    /// <summary>The place to stand to cut this tree, or null when the action hits nothing round.</summary>
    /// <param name="act">The action of the person.</param>
    /// <param name="from">The body comes from this side.</param>
    /// <param name="height">The height of the body.</param>
    /// <param name="isAtEyes">The camera is at the eyes, so the arms are a little farther before the body.</param>
    public Stance? For(Act act, Vector2 from, float height, bool isAtEyes)
    {
        if (act.Deed != Deed.Chop || land.TreeOf(act.Target) is not { } tree)
        {
            return null;
        }
        var (edge, cut) = crowd.Hit(Move.Chop, height, isAtEyes);
        var (middle, radius) = tree.TrunkAt(edge.Y);
        return Stance.At(Plain(from), Plain(middle), radius, new(edge.X, edge.Z), new(cut.X, cut.Z));
    }

    /// <summary>The place in a building where the tool of this worker meets the wall or the rock.</summary>
    /// <param name="view">The building.</param>
    /// <param name="motion">The work.</param>
    /// <param name="number">Each worker has another number, and so another place.</param>
    /// <param name="height">The height of the body.</param>
    /// <param name="isAtEyes">The camera is at the eyes.</param>
    public Transform3D At(BuildingView view, Move motion, int number, float height, bool isAtEyes)
    {
        var type = view.Building.Type;
        if (!_walls.TryGetValue((type, motion, isAtEyes), out var walls))
        {
            var high = crowd.Hit(motion, UsualHeight, isAtEyes).Edge.Y;
            _walls[(type, motion, isAtEyes)] = walls = motion == Move.Hammer ? Walls(view.Model, high) : Rocks(view.Model, high);
        }

        // Steps of the golden ratio: people with near numbers never get the same place.
        var wall = walls[motion == Move.Hammer ? (int)(number * 0.618034 % 1 * walls.Length) : number % walls.Length];
        var edge = crowd.Hit(motion, height, isAtEyes).Edge;
        return wall * new Transform3D(Basis.Identity, new(-edge.X, 0, Stance.Bite - edge.Z));
    }

    /// <summary>The place of the edge at a hit of this body.</summary>
    public Vector3 Edge(Move motion, Vector3 feet, float direction, float height, bool isAtEyes)
    {
        var edge = crowd.Hit(motion, height, isAtEyes).Edge;
        return feet + new Vector3(edge.X, edge.Y, edge.Z).Rotated(Vector3.Up, direction);
    }

    private static System.Numerics.Vector2 Plain(Vector2 v) => new(v.X, v.Y);

    // The builders stand around the walls.
    private static Transform3D[] Walls(BuildingModel model, float high)
    {
        var (ground, places) = (model.Ground.Grow(Outside), new List<Transform3D>());
        foreach (var way in (Vector3[])[Vector3.Forward, Vector3.Left, Vector3.Back, Vector3.Right])
        {
            var side = new Vector3(-way.Z, 0, way.X);
            var middle = new Vector3(ground.GetCenter().X, high, ground.GetCenter().Y) - (way * (way.X == 0 ? ground.Size.Y : ground.Size.X) / 2);
            var wide = way.X == 0 ? ground.Size.X : ground.Size.Y;
            var hits = Enumerable.Range(0, PlacesOnSide)
                .Select(i => middle + (side * wide * (((i + 0.5f) / PlacesOnSide) - 0.5f)))
                .Select(from => (From: from, Far: model.FarTo(from, way) ?? float.MaxValue)).ToArray();
            var nearest = hits.Min(hit => hit.Far);
            places.AddRange(hits.Where(hit => hit.Far < Farthest + Outside && hit.Far < nearest + Hole)
                .Select(hit => Facing(way, (hit.From + (way * hit.Far)) with { Y = 0.03f })));
        }
        return places.Count > 0 ? [.. places] : [Facing(Vector3.Forward, new(model.Ground.GetCenter().X, 0.03f, model.Ground.End.Y))];
    }

    // The model says where the workers of a quarry stand. The rock before them can be nearer or farther, and there is
    // room for more people beside them.
    private static Transform3D[] Rocks(BuildingModel model, float high)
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
        return places.Count > 0 ? [.. places] : [model.Work(0).Orthonormalized()];
    }

    private static Transform3D Facing(Vector3 way, Vector3 at) => new(new Basis(Vector3.Up, Mathf.Atan2(way.X, way.Z)), at);
}
