using Godot;
using Terra.Game.Buildings;
using Terra.Game.People;

namespace Terra.Game.Play;

/// <summary>
/// The way of a builder on a bridge that is not ready. In the rules, the builder stands at its first cell, on the bank. The
/// picture shows the builder at the last posts, so the body must go there and come back on the floor, and never through the
/// air over the river.
/// </summary>
internal sealed class DeckWays(CityView city)
{
    // Up to here, a builder is on the bank. In metres from the front end.
    private const float Bank = 1.1f;

    // Between the rails.
    private const float Aside = 0.6f;

    private readonly Dictionary<int, BridgeView> _on = [];

    /// <summary>The bridge on which this person works, or from which the person still comes back. Else null.</summary>
    /// <param name="person">The number of the person.</param>
    /// <param name="target">The building of the work, or 0 for a person who does not hammer.</param>
    /// <param name="at">The place of the body in the last picture.</param>
    /// <param name="rules">The place in the rules.</param>
    public BridgeView? Of(int person, int target, Vector2 at, Vector2 rules)
    {
        if (city.Bridges.TryGetValue(target, out var bridge) && Mathf.Abs(bridge.Local(rules).X) < 1.1f && bridge.Local(rules).Y is > -0.1f and < 2.1f)
        {
            return _on[person] = bridge;
        }
        if (!_on.TryGetValue(person, out var last))
        {
            return null;
        }
        if (!GodotObject.IsInstanceValid(last) || last.Local(at).Y < Bank + 0.05f)
        {
            _on.Remove(person);
            return null;
        }
        return last;
    }

    /// <summary>What the body of a builder does in this picture.</summary>
    /// <param name="bridge">The bridge.</param>
    /// <param name="from">The place in the last picture.</param>
    /// <param name="rules">The place in the rules.</param>
    /// <param name="post">The place at the posts or the boards, with its Z to them, and the motion there. Null for a person who does not build.</param>
    /// <param name="motion">The motion in the rules.</param>
    /// <param name="walked">The body walked in the last picture.</param>
    /// <param name="pace">The longest way in a second, in metres.</param>
    /// <param name="seconds">The time since the last picture, or 0 in a pause.</param>
    public static (Vector2 Place, Move Motion, float Pace, Vector2? Face) Next(
        BridgeView bridge, Vector2 from, Vector2 rules, (Transform3D Place, Move Motion)? post, Move motion, bool walked, float pace, float seconds)
    {
        // Between two actions, the builder waits at the posts.
        var stays = post is null && motion == Move.Idle && bridge.Local(rules) is { Y: > -0.1f and < 2.1f };
        var next = stays ? from : Step(bridge, from, post is { } spot ? new(spot.Place.Origin.X, spot.Place.Origin.Z) : null, pace * seconds);
        var made = next - from;
        if (seconds <= 0 && walked)
        {
            return (next, Move.Walk, pace, null);
        }
        return made.LengthSquared() > 1e-6f ? (next, Move.Walk, made.Length() / seconds, made)
            : post is { } wall ? (next, wall.Motion, 0, new(wall.Place.Basis.Z.X, wall.Place.Basis.Z.Z))
            : (next, Move.Idle, 0, null);
    }

    private static Vector2 Step(BridgeView bridge, Vector2 from, Vector2? work, float far)
    {
        var here = bridge.Local(from);
        var goal = work is { } place ? bridge.Local(place) : new(Mathf.Clamp(here.X, -Aside, Aside), Bank - 0.1f);
        for (var i = 0; i < 3 && far > 0; i++)
        {
            // From the side of the bank, the body first goes to the middle of the first boards.
            var isBeside = Mathf.Abs(here.X) > Aside + 0.35f || here.Y < 0;
            var next = isBeside && goal.Y > Bank ? new(0, 0.4f) : goal;
            var made = here.DistanceTo(next);
            (here, far) = (here.MoveToward(next, far), far - made);
        }
        return bridge.World(here.X, here.Y);
    }
}
