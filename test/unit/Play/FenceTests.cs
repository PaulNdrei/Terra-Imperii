using System.Numerics;
using Terra.Play.Work;
using Xunit;

namespace Terra.Play.Tests;

/// <summary>A builder goes around a site and never through its walls.</summary>
public sealed class FenceTests
{
    private const float Step = 0.1f;

    // A site of 8 by 6 metres. South is the front.
    private static readonly Fence Site = new(new(-4, -3), new(4, 3));

    public static TheoryData<float, float, float, float> Places => new()
    {
        // The place and the way to the wall: at each side, and one deep in the hollow of a wall.
        { 0, -3.2f, 0, 1 }, { -4.3f, 1, 1, 0 }, { 4.3f, -2, -1, 0 }, { 1, 3.4f, 0, -1 }, { -3, -1.6f, 0, 1 }, { 2.5f, 0.5f, -1, 0 },
    };

    [Theory]
    [MemberData(nameof(Places))]
    public void The_way_to_a_place_and_back_goes_around(float east, float south, float wayEast, float waySouth)
    {
        var (door, place, way) = (new Vector2(0, 4.5f), new Vector2(east, south), new Vector2(wayEast, waySouth));
        var there = Walk(door, place, way);
        Assert.All(there, at => Assert.True(IsAllowed(at, place, way), $"{at} is in the site."));
        Assert.All(Walk(there[^1], door, null, way), at => Assert.True(IsAllowed(at, place, way), $"{at} is in the site on the way back."));
    }

    [Fact]
    public void A_builder_who_gets_another_wall_goes_around_too()
    {
        (Vector2 Place, Vector2 Way)[] walls = [(new(-3.8f, 1), new(1, 0)), (new(3.8f, 1), new(-1, 0)), (new(1, -2.8f), new(0, 1)), (new(1, 2.8f), new(0, -1))];
        foreach (var (old, stood) in walls)
        {
            foreach (var (place, way) in walls)
            {
                Assert.All(Walk(old, place, way, stood), at => Assert.True(IsAllowed(at, old, stood) || IsAllowed(at, place, way), $"{at} is in the site from {old} to {place}."));
            }
        }
    }

    [Fact]
    public void The_way_is_the_shorter_one()
    {
        Assert.All(Walk(new(3, 4), new(3, -4), new(0, 1)), at => Assert.True(at.X > 0));
        Assert.All(Walk(new(-3, 4), new(-3, -4), new(0, 1)), at => Assert.True(at.X < 0));
    }

    [Fact]
    public void A_goal_with_nothing_between_is_reached_at_once()
    {
        Assert.Equal(new(9, 0), Site.Next(new(5, 0), new(9, 0), null));
        Assert.True(Site.Parts(new(0, 5), new(0, -5)));
        Assert.False(Site.Parts(new(0, 5), new(9, 5)));
    }

    [Fact]
    public void A_body_in_the_site_comes_out_at_the_nearest_side()
    {
        Assert.Equal(new(0, 3), Site.Outside(new(0, 2)));
        Assert.Equal(new(-4, 1), Site.Outside(new(-3.5f, 1)));
        Assert.Equal(new(7, 7), Site.Outside(new(7, 7)));
    }

    private static bool IsAllowed(Vector2 at, Vector2 place, Vector2 way)
    {
        const float skin = 0.01f;
        var isInside = at.X > Site.Low.X + skin && at.X < Site.High.X - skin && at.Y > Site.Low.Y + skin && at.Y < Site.High.Y - skin;

        // Only straight in from the side of its place.
        var to = place - at;
        return !isInside || (MathF.Abs((to.X * way.Y) - (to.Y * way.X)) < 0.02f && Vector2.Dot(to, way) > -skin);
    }

    private static List<Vector2> Walk(Vector2 from, Vector2 goal, Vector2? way, Vector2? stood = null)
    {
        List<Vector2> places = [from];
        while (Vector2.Distance(places[^1], goal) > 0.001f)
        {
            Assert.True(places.Count < 400, $"It is stuck at {places[^1]}.");
            var to = Site.Next(places[^1], goal, way, stood) - places[^1];
            places.Add(places[^1] + (to.Length() <= Step ? to : Vector2.Normalize(to) * Step));
        }
        return places;
    }
}
