using Terra.Sim.Terrain;
using Xunit;

namespace Terra.Sim.Tests.Terrain;

public sealed class RiverTests
{
    public static TheoryData<ulong> Seeds => [1, 2, 3, 12];

    [Theory]
    [MemberData(nameof(Seeds))]
    public void The_river_comes_from_the_east_edge_and_never_rises_on_its_way_to_the_sea(ulong seed)
    {
        var land = Lands.Of(seed);
        var reached = new bool[land.Columns + 1, land.Rows + 1];
        var open = new Stack<(int C, int R)>(Lands.Corners(land).Where(at => Lands.IsSea(land, at.C, at.R)));
        // Walk upstream from the sea: the water level can only stay or rise.
        while (open.TryPop(out var at))
        {
            foreach (var (c, r) in Lands.Around(land, at.C, at.R))
            {
                if (!reached[c, r] && Lands.IsRiver(land, c, r) && land.CornerWater(c, r) >= land.CornerWater(at.C, at.R))
                {
                    reached[c, r] = true;
                    open.Push((c, r));
                }
            }
        }
        var river = Lands.Corners(land).Where(at => Lands.IsRiver(land, at.C, at.R)).ToArray();
        Assert.Contains(river, at => at.C == land.Columns && reached[at.C, at.R]);
        Assert.DoesNotContain(river, at => !reached[at.C, at.R]);
    }

    [Theory]
    [MemberData(nameof(Seeds))]
    public void The_banks_of_the_river_are_not_below_the_water(ulong seed)
    {
        var land = Lands.Of(seed);
        var low =
            from at in Lands.Corners(land)
            where Lands.IsRiver(land, at.C, at.R)
            from next in Lands.Around(land, at.C, at.R)
            where !Lands.IsRiver(land, next.C, next.R) && !Lands.IsSea(land, next.C, next.R)
            where land.CornerHeight(next.C, next.R) < land.CornerWater(at.C, at.R) - 100
            select next;
        Assert.Empty(low);
    }

    [Theory]
    [MemberData(nameof(Seeds))]
    public void Water_is_given_for_each_corner_next_to_water(ulong seed)
    {
        var land = Lands.Of(seed);
        var missing =
            from at in Lands.Corners(land)
            where Lands.IsRiver(land, at.C, at.R) || Lands.IsSea(land, at.C, at.R)
            from next in Lands.Around(land, at.C, at.R)
            where land.CornerWater(next.C, next.R) == Land.NoWater
            select next;
        Assert.Empty(missing);
    }
}
