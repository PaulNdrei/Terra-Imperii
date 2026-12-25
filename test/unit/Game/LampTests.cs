using Godot;
using Terra.Game.Lamps;
using Xunit;

namespace Terra.Game.Tests;

/// <summary>Each light comes from a thing of the model.</summary>
public sealed class LampTests
{
    [Fact]
    public void A_building_with_no_lamp_has_no_light() => Assert.Empty(Of(false, "Door", "Work1", "Smoke"));

    [Fact]
    public void Each_lamp_gives_one_light_a_little_over_its_marker()
    {
        var lamp = Assert.Single(Of(false, "Door", "Lamp1"));
        Assert.Equal(LampKind.Oil, lamp.Kind);
        Assert.InRange(lamp.Place.Origin.Y, 2.01f, 2.2f);
    }

    [Fact]
    public void A_fire_gives_light_only_while_it_burns()
    {
        Assert.Empty(Of(false, "Fire1", "YardFire1"));
        Assert.Equal([LampKind.Hearth, LampKind.Fire], Of(true, "Fire1", "YardFire1").Select(lamp => lamp.Kind));
    }

    [Fact]
    public void The_windows_of_a_home_with_a_fire_are_warmer_and_move_more()
    {
        var (cold, warm) = (Assert.Single(Of(false, "Window1")), Assert.Single(Of(true, "Window1")));
        Assert.True(warm.Color.G < cold.Color.G);
        Assert.True(warm.Flicker > cold.Flicker);
    }

    private static Lamp[] Of(bool isBurning, params string[] markers) =>
        [.. Lamp.OfBuilding(markers.Select(name => KeyValuePair.Create(name, new Transform3D(Basis.Identity, new(1, 2, 3)))), Transform3D.Identity, isBurning)];
}
