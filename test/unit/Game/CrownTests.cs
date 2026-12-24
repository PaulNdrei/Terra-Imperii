using Terra.Game.Land;
using Xunit;

namespace Terra.Game.Tests;

/// <summary>What a near tree shows while it loses its leaves, and while they come back.</summary>
public sealed class CrownTests
{
    [Fact]
    public void A_tree_shows_one_crown_until_its_leaves_are_gone()
    {
        Assert.Equal((true, false, false), BareTrees.Shown(0));
        Assert.Equal((false, false, true), BareTrees.Shown(1));
        foreach (var winter in Enumerable.Range(1, 9).Select(part => part / 10f))
        {
            // Only this crown can have holes, and the limbs are already behind them.
            Assert.Equal((false, true, true), BareTrees.Shown(winter));
        }
    }
}
