using System.Numerics;
using Terra.Play.Life;
using Xunit;

namespace Terra.Play.Tests;

/// <summary>No animal stands in another animal, in a trunk or in a rock.</summary>
public sealed class OwnGroundTests
{
    private const float Room = 1.1f;

    private static readonly Round[] Wood = [new(new(4, 0), 0.6f), new(new(-3, 2), 0.8f), new(new(1, -5), 0.6f), new(new(0, 6), 0.7f)];

    [Fact]
    public void Each_animal_of_a_herd_gets_its_own_place()
    {
        for (var seed = 0; seed < 100; seed++)
        {
            var random = new Random(seed);
            List<Round> taken = [.. Wood];
            for (var i = 0; i < 5; i++)
            {
                var place = OwnGround.Find(() => Any(random, 6.3f), Room, taken);
                Assert.NotNull(place);
                Assert.True(IsFree(place.Value, taken), $"Seed {seed}, animal {i}.");
                taken.Add(new(place.Value, Room));
            }
        }
    }

    [Fact]
    public void Without_a_free_place_there_is_no_answer()
    {
        Assert.Null(OwnGround.Find(() => Vector2.One, Room, [new(Vector2.Zero, 1)]));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(0.3f)]
    [InlineData(-0.8f)]
    [InlineData(3)]
    public void A_walk_goes_around_a_trunk_and_ends_at_its_goal(float aside)
    {
        var (at, goal) = (new Vector2(-8, aside), new Vector2(8, 0));
        Round[] trunk = [new(Vector2.Zero, 0.6f)];
        var steps = 0;
        while (Vector2.Distance(at, goal) > 0.25f)
        {
            at = OwnGround.Step(at, at + (Vector2.Normalize(OwnGround.Toward(at, goal, Room, trunk) - at) * 0.05f), Room, trunk);
            Assert.True(IsFree(at, trunk), $"It is in the trunk at {at}.");
            Assert.True(steps++ < 500, $"It is stuck at {at}.");
        }
    }

    [Fact]
    public void A_whole_herd_that_changes_places_never_touches()
    {
        var random = new Random(3);
        Vector2[] goals = [new(-6, -6), new(6, 6), new(-6, 6), new(6, -6), new(0, -9)];
        var places = goals.Reverse().ToArray();
        for (var step = 0; step < 4000; step++)
        {
            for (var i = 0; i < places.Length; i++)
            {
                Round[] others = [.. Wood, .. places.Where((_, other) => other != i).Select(place => new Round(place, Room))];
                if (Vector2.Distance(places[i], goals[i]) > 0.25f)
                {
                    var way = OwnGround.Toward(places[i], goals[i], Room, others) - places[i];
                    places[i] = OwnGround.Step(places[i], places[i] + (Vector2.Normalize(way) * 0.05f), Room, others);
                }
                else if (step < 3000 && random.Next(200) == 0)
                {
                    goals[i] = OwnGround.Find(() => Any(random, 8), Room, others) ?? goals[i];
                }
                Assert.True(IsFree(places[i], others), $"Step {step}, animal {i} at {places[i]}.");
            }
        }
    }

    [Fact]
    public void An_animal_that_begins_in_a_trunk_comes_out_of_it()
    {
        Round[] trunk = [new(Vector2.Zero, 0.6f)];
        Assert.True(IsFree(OwnGround.Step(Vector2.Zero, Vector2.Zero, Room, trunk), trunk));
        Assert.True(IsFree(OwnGround.Step(new(0.2f, 0), new(0.25f, 0), Room, trunk), trunk));
    }

    private static bool IsFree(Vector2 at, IEnumerable<Round> taken) => taken.All(round => Vector2.Distance(at, round.Middle) > round.Radius + Room - 0.001f);

    private static Vector2 Any(Random random, float far)
    {
        var (sin, cos) = MathF.SinCos(random.NextSingle() * MathF.Tau);
        return new Vector2(cos, sin) * (MathF.Sqrt(random.NextSingle()) * far);
    }
}
