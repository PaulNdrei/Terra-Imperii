using Terra.Game.People;
using Xunit;

namespace Terra.Game.Tests;

/// <summary>A person keeps one walk, and neighbors do not walk like copies.</summary>
public sealed class MannerTests
{
    [Fact]
    public void Women_and_men_never_have_the_same_way()
    {
        var men = Enumerable.Range(1, 500).Select(id => Manners.Of(Figure.Man, id)).ToHashSet();
        var women = Enumerable.Range(1, 500).Select(id => Manners.Of(Figure.Woman, id)).ToHashSet();
        Assert.Equal(3, men.Count);
        Assert.Equal(3, women.Count);
        Assert.Empty(men.Select(way => way.Rest).Intersect(women.Select(way => way.Rest)));
        Assert.Empty(men.Select(way => way.Walk).Intersect(women.Select(way => way.Walk)));
    }

    [Theory]
    [InlineData(Figure.Man)]
    [InlineData(Figure.Woman)]
    public void Each_walk_is_common(object figure)
    {
        var shares = Enumerable.Range(1, 900).GroupBy(id => Manners.Of((Figure)figure, id)).Select(group => group.Count());
        Assert.All(shares, count => Assert.InRange(count, 270, 330));
    }

    [Fact]
    public void Only_the_age_changes_the_way()
    {
        Assert.Equal(Manners.Of(Figure.Boy, 7), Manners.Of(Figure.Girl, 12));
        Assert.Equal(Manners.Of(Figure.OldMan, 7), Manners.Of(Figure.OldWoman, 12));
        Assert.NotEqual(Manners.Of(Figure.Boy, 7), Manners.Of(Figure.Man, 7));
        Assert.NotEqual(Manners.Of(Figure.OldMan, 7), Manners.Of(Figure.Man, 7));
    }

    // A family or a group of workers has numbers near each other.
    [Fact]
    public void Two_people_with_near_numbers_have_another_walk_or_land_their_feet_at_other_moments()
    {
        for (var id = 1; id < 400; id++)
        {
            for (var other = id + 1; other < id + 13; other++)
            {
                var apart = MathF.Abs(Manners.FirstStep(Person.ChanceOf(id)) - Manners.FirstStep(Person.ChanceOf(other)));
                Assert.True(MathF.Min(apart, 0.5f - apart) > 0.025f || Manners.Of(Figure.Man, id) != Manners.Of(Figure.Man, other), $"{id} and {other}");
            }
        }
    }
}
