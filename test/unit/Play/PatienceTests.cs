using System.Numerics;
using Terra.Play.Life;
using Xunit;

namespace Terra.Play.Tests;

/// <summary>An animal that cannot come to its goal does not walk on one spot for ever.</summary>
public sealed class PatienceTests
{
    [Fact]
    public void It_ends_only_when_the_goal_comes_no_nearer()
    {
        var patience = new Patience();
        for (var far = 20f; far > 1; far -= 0.05f)
        {
            Assert.False(patience.Ends(far, 0.1f));
        }
        Assert.False(patience.Ends(1, 1));
        Assert.True(patience.Ends(1, 5));

        // The next goal starts again.
        Assert.False(patience.Ends(9, 0.1f));
    }

    [Fact]
    public void A_way_around_a_wide_thing_does_not_end_it()
    {
        // 2 seconds go away from the goal, then it comes nearer again.
        var patience = new Patience();
        Assert.False(patience.Ends(5, 0.1f));
        Assert.False(patience.Ends(5.5f, 1));
        Assert.False(patience.Ends(5.2f, 1));
        Assert.False(patience.Ends(4.5f, 0.1f));
        Assert.False(patience.Ends(4.8f, 2));
    }

    [Fact]
    public void Every_walk_in_a_thick_wood_ends()
    {
        for (var seed = 0; seed < 200; seed++)
        {
            var random = new Random(seed);
            Round[] wood = [.. Enumerable.Range(0, 25).Select(_ => new Round(Any(random), 0.35f))];
            if (OwnGround.Find(() => Any(random), 0.98f, wood) is not { } at || OwnGround.Find(() => Any(random), 0.98f, wood) is not { } goal)
            {
                continue;
            }
            var patience = new Patience();
            var steps = 0;
            while (Vector2.Distance(at, goal) is > 0.25f and var far && !patience.Ends(far, 0.1f))
            {
                at = OwnGround.Step(at, at + (Vector2.Normalize(OwnGround.Toward(at, goal, 0.98f, wood) - at) * 0.09f), 0.98f, wood);
                Assert.True(steps++ < 1500, $"Seed {seed} never ends.");
            }
        }
    }

    private static Vector2 Any(Random random) => new((random.NextSingle() * 24) - 12, (random.NextSingle() * 24) - 12);
}
