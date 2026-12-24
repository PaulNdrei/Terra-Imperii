using Godot;
using Terra.Game.Land;
using Terra.Play.Maps;
using Terra.Sim.Terrain;
using Xunit;
using SimLand = Terra.Sim.Terrain.Land;

namespace Terra.Game.Tests;

/// <summary>The ground looks like a real land: the water and the shape decide what grows, and nothing stands in rows.</summary>
public sealed class GroundTests
{
    private static readonly Spot Flat = new(0.7f, 0, 0, 0, 1, 0.5f, 0.5f, 0.5f);

    private static readonly Lazy<(Relief Relief, GroundKinds Kinds)> Hills = new(() =>
    {
        var relief = new Relief(NewGame.Create(GameChoices.Land(12), []).All<SimLand>()[0].Component);
        return (relief, new GroundKinds(relief, LandCharacter.New));
    });

    private static readonly Lazy<List<(PlantKind Kind, Copy Copy)>> Plants = new(() =>
    {
        var (relief, kinds) = Hills.Value;
        var none = new float[relief.Size * relief.Size];
        return [.. Enumerable.Range(0, 100).SelectMany(i => Undergrowth.Find(relief, kinds, none, none, 9 + (i % 10), 9 + (i / 10)))];
    });

    [Fact]
    public void A_hollow_is_greener_and_darker_than_a_ridge()
    {
        var hollow = GroundKinds.Of(Flat with { Hollow = 1.5f, Valley = 5 });
        var ridge = GroundKinds.Of(Flat with { Hollow = -1.5f, Valley = -5 });
        Assert.True(hollow.Green > ridge.Green + 0.2f);
        Assert.True(hollow.Light < 0.4f && ridge.Light > 0.6f);
        Assert.Equal(0.5f, GroundKinds.Of(Flat).Light);
    }

    [Fact]
    public void Stones_and_dry_earth_are_on_hills_and_not_on_a_wet_meadow()
    {
        var meadow = GroundKinds.Of(Flat with { Rough = 0.8f });
        var hill = GroundKinds.Of(Flat with { Growth = 0.1f, Slope = 0.15f, Hollow = -1, Rough = 0.8f });
        Assert.Equal(0, meadow.Gravel);
        Assert.True(hill.Gravel > 0.5f && hill.Bare > meadow.Bare + 0.3f, $"{hill} {meadow}");
        Assert.True(GroundKinds.Of(Flat with { Slope = 0.08f, Stony = 1.5f }).Gravel > GroundKinds.Of(Flat with { Slope = 0.08f }).Gravel);
    }

    [Fact]
    public void The_kinds_of_a_land_have_no_step()
    {
        var (relief, kinds) = Hills.Value;
        var size = relief.Size;
        foreach (var (name, values) in (ReadOnlySpan<(string, float[])>)[("green", kinds.Green), ("high", kinds.High), ("light", kinds.Light), ("bare", kinds.Bare), ("gravel", kinds.Gravel)])
        {
            var most = Enumerable.Range(0, size - 1).Max(i => Mathf.Abs(values[(700 * size) + i] - values[(700 * size) + i + 1]));
            Assert.True(most is > 0.001f and < 0.3f, $"{name}: {most}");
        }
    }

    [Theory]
    [InlineData(5)]
    [InlineData(6)]
    public void The_corners_between_two_known_ones_get_their_middle(int size)
    {
        var values = new float[size * size];
        for (var i = 0; i < values.Length; i++)
        {
            values[i] = (i % size % 2) + (i / size % 2) == 0 ? (i % size) + (i / size) : -99;
        }
        GroundKinds.FillBetween(values, size);
        // The last line of an even size has no second neighbour, so it repeats the one before.
        Assert.All(Enumerable.Range(0, values.Length), i => Assert.InRange(values[i], (i % size) + (i / size) - 2, (i % size) + (i / size)));
        Assert.Equal(4, values[(1 * size) + 3]);
    }

    [Fact]
    public void The_grass_beside_a_small_hut_is_worn_softly()
    {
        const int size = 21;
        var cleared = new float[size * size];
        for (var i = 0; i < 9; i++)
        {
            cleared[((9 + (i / 3)) * size) + 9 + (i % 3)] = 1;
        }
        var worn = GroundCover.Around(cleared, size);
        var line = Enumerable.Range(10, 11).Select(column => worn[(10 * size) + column]).ToList();
        Assert.Equal(1, line[0]);
        Assert.InRange(line[2], 0.1f, 0.9f);
        Assert.Equal(line.OrderDescending(), line);
        Assert.Equal(0, line[^1], 5);
    }

    [Fact]
    public void Stones_and_plants_stand_in_groups_with_empty_ground_between_them()
    {
        // Against the same number of places with no order, a group has a much nearer neighbour.
        foreach (var kind in (PlantKind[])[PlantKind.TallGrass, PlantKind.Flowers])
        {
            var places = Plants.Value.Where(item => item.Kind == kind).Select(item => new Vector2(item.Copy.Place.X, item.Copy.Place.Z)).ToList();
            Assert.True(places.Count > 500, $"{places.Count} {kind}");
            var area = 630f * 630;
            var near = places.Take(400).Average(place => places.Where(other => other != place).Min(place.DistanceTo));
            Assert.True(near < 0.5f * Mathf.Sqrt(area / places.Count) * 0.8f, $"{kind}: {near}");
        }
    }

    // On a grid, the rest of a place after the step of the grid is the same for many plants. That is what an eye sees as rows.
    [Fact]
    public void No_kind_stands_in_rows()
    {
        foreach (var kind in Plants.Value.GroupBy(item => item.Kind).Where(kind => kind.Count() > 200))
        {
            foreach (var step in (float[])[3, PlantGroups.Slot])
            {
                foreach (var along in (Func<Copy, float>[])[copy => copy.Place.X, copy => copy.Place.Z])
                {
                    var parts = kind.CountBy(item => (int)(Mathf.PosMod(along(item.Copy), step) / step * 6)).Select(part => part.Value).ToList();
                    Assert.True(parts.Max() < 1.9f * kind.Count() / 6, $"{kind.Key} at {step}: {string.Join(' ', parts)}");
                }
            }
        }
    }

    [Fact]
    public void Nothing_stands_in_a_stone_or_a_bush_and_all_stand_on_the_ground()
    {
        var relief = Hills.Value.Relief;
        var plants = Plants.Value;
        Assert.All(plants, item => Assert.Equal(relief.HeightAt(item.Copy.Place.X, item.Copy.Place.Z), item.Copy.Place.Y, 0.001f));
        var tile = Undergrowth.Find(relief, Hills.Value.Kinds, new float[relief.Size * relief.Size], new float[relief.Size * relief.Size], 12, 12);
        var solid = tile.Where(item => item.Kind is PlantKind.Bush or PlantKind.LowBush or PlantKind.Stone).ToList();
        foreach (var (_, hard) in solid)
        {
            Assert.DoesNotContain(tile, item => item.Copy != hard && item.Kind is not (PlantKind.Pebble or PlantKind.Reeds)
                && new Vector2(item.Copy.Place.X - hard.Place.X, item.Copy.Place.Z - hard.Place.Z).Length() < hard.Size.X * 0.7f);
        }
    }

    [Fact]
    public void A_group_never_leaves_its_reach_and_its_largest_one_is_in_the_middle()
    {
        for (var i = 0; i < 400; i++)
        {
            var group = PlantGroups.Of(i % 20, i / 20, 500, _ => 1, (3, 9), 5).ToList();
            Assert.InRange(group.Count, 3, 9);
            Assert.All(group.Skip(1), member => Assert.True(member.Size < group[0].Size && member.Place.DistanceTo(group[0].Place) <= PlantGroups.Most));
        }
        Assert.Empty(PlantGroups.Of(3, 3, 500, _ => 0, (3, 9), 5));
    }
}
