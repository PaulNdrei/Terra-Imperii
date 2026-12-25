using Godot;
using Terra.Game.Goods;
using Terra.Game.Land;
using Terra.Sim.Civilizations;
using Terra.Sim.Goods;
using Xunit;

namespace Terra.Game.Tests;

public sealed class GoodPhotoTests
{
    private static float ShareOfBlue(Action<Sculpt> draw)
    {
        var sculpt = new Sculpt();
        draw(sculpt);
        return sculpt.Colors.Count(color => color.B > color.R * 1.05f) / (float)sculpt.Colors.Count;
    }

    // The person could not recognize the jar in the top bar. In the world, a jar is right.
    [Fact]
    public void Water_is_a_blue_drop_on_a_button_and_a_jar_in_the_hands()
    {
        foreach (var people in Enum.GetValues<Civilization>())
        {
            var look = GoodLooks.Of(Good.Water, people);
            Assert.Equal(1, ShareOfBlue(look.Photo!), 2);
            Assert.InRange(ShareOfBlue(look.Draw), 0, 0.2f);
        }
    }

    [Fact]
    public void The_drop_has_its_point_at_the_top_and_a_round_foot()
    {
        var sculpt = new Sculpt();
        GoodMeshes.Drop(sculpt);
        var widest = sculpt.Points.MaxBy(point => new Vector2(point.X, point.Z).Length());
        Assert.InRange(widest.Y / sculpt.Points.Max(point => point.Y), 0.2f, 0.45f);
    }
}
