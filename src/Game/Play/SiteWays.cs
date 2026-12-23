using Godot;
using Terra.Game.Buildings;
using Terra.Game.People;
using Terra.Play.Work;
using Terra.Sim.Terrain;

namespace Terra.Game.Play;

/// <summary>
/// The way of a builder around a site. In the rules, a builder stands in the site, behind its entrance. The picture shows
/// the builder at a wall, so without this the body would walk through the stones to its place and back.
/// </summary>
internal sealed class SiteWays(CityView city)
{
    // The ground of the model, and some air for the shoulders. The goods of a site lie before its front.
    private const float Air = 0.35f;
    private const float Goods = 1.9f;

    private readonly Dictionary<int, Around> _around = [];

    public void Forget(int person) => _around.Remove(person);

    /// <summary>Says if this person goes around a building now. It ends when nothing is between the body and its place in the rules.</summary>
    /// <param name="person">The number of the person.</param>
    /// <param name="motion">What the person does.</param>
    /// <param name="target">The building of the work.</param>
    /// <param name="at">The place in the rules.</param>
    public bool Start(int person, Move motion, int target, Vector2 at)
    {
        if (motion is not (Move.Hammer or Move.Walk or Move.Idle))
        {
            Forget(person);
            return false;
        }
        var view = motion == Move.Hammer ? city.Views.GetValueOrDefault(target) : SiteAt(at);
        if (view is not null && !(_around.TryGetValue(person, out var known) && known.View == view))
        {
            _around[person] = new(view, FenceOf(view));
        }
        return _around.TryGetValue(person, out var around) && (view is not null || !around.IsDone);
    }

    /// <summary>The place of the body in this picture.</summary>
    /// <param name="person">The number of the person.</param>
    /// <param name="from">The place in the last picture.</param>
    /// <param name="goal">The place at the wall, or the place in the rules.</param>
    /// <param name="front">The way to the wall, or null for a person who does not work.</param>
    /// <param name="far">The longest step, in metres.</param>
    public Vector2 Next(int person, Vector2 from, Vector2 goal, Vector2? front, float far)
    {
        var around = _around[person];
        var way = front is { } side ? Plain(side) : (System.Numerics.Vector2?)null;
        around.Stood = way ?? around.Stood;
        var (at, to) = (from, goal);

        // A fast game makes long steps, so one step can go over some corners.
        for (var i = 0; i < 6 && far > 0; i++)
        {
            var next = around.Fence.Next(Plain(at), Plain(goal), way, around.Stood);
            to = new(next.X, next.Y);
            var made = at.DistanceTo(to);
            (at, far) = (at.MoveToward(to, far), far - made);
            if (made < 0.001f)
            {
                break;
            }
        }
        around.IsDone = front is null && !around.Fence.IsInside(Plain(goal)) && at.DistanceTo(goal) < 0.05f;
        return at;
    }

    private static Fence FenceOf(BuildingView view)
    {
        var isSite = !view.IsReady && !view.IsDown;
        var ground = view.Model.Ground.GrowIndividual(Air, Air, Air, isSite ? Goods : Air);
        var (one, other) = (view.Transform * new Vector3(ground.Position.X, 0, ground.Position.Y), view.Transform * new Vector3(ground.End.X, 0, ground.End.Y));
        return new(new(Mathf.Min(one.X, other.X), Mathf.Min(one.Z, other.Z)), new(Mathf.Max(one.X, other.X), Mathf.Max(one.Z, other.Z)));
    }

    private BuildingView? SiteAt(Vector2 at)
    {
        var cell = new Cell((int)(at.X / 2), (int)(at.Y / 2));
        return city.Views.Values.FirstOrDefault(view => !view.IsReady && view.Building.Covers(cell));
    }

    private static System.Numerics.Vector2 Plain(Vector2 v) => new(v.X, v.Y);

    private sealed class Around(BuildingView view, Fence fence)
    {
        public BuildingView View => view;

        public Fence Fence => fence;

        public System.Numerics.Vector2? Stood { get; set; }

        public bool IsDone { get; set; }
    }
}
