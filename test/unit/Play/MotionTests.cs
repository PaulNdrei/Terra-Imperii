using Terra.Play.Motion;
using Xunit;

namespace Terra.Play.Tests;

/// <summary>A small land of noise that the camera passes, with a square thing in its middle.</summary>
public sealed class MotionTests
{
    private const int Wide = 160;
    private const int High = 96;

    [Fact]
    public void A_smooth_movement_gives_no_alarm() => Assert.Empty(Jumps(30, i => (i * 1.3, 1)));

    [Fact]
    public void A_slow_fade_gives_no_alarm() => Assert.Empty(Jumps(40, i => (i * 0.7, Math.Clamp((i - 10) / 16.0, 0, 1))));

    [Theory]
    [InlineData(0)]
    [InlineData(2.4)]
    public void A_thing_that_appears_in_one_picture_is_a_jump(double speed)
    {
        var (picture, patch) = Assert.Single(Jumps(30, i => (i * speed, i < 14 ? 0 : 1)));
        Assert.Equal(14, picture);
        Assert.InRange(patch.Middle.X, 64, 96);
        Assert.InRange(patch.Middle.Y, 32, 64);
    }

    [Fact]
    public void After_a_restart_the_new_place_is_no_jump()
    {
        var finder = new JumpFinder();
        var found = 0;
        for (var i = 0; i < 24; i++)
        {
            if (i == 12)
            {
                finder.Restart();
            }
            found += finder.Add(Draw(i < 12 ? 0 : 5_000, 1)).Count;
        }
        Assert.Equal(0, found);
    }

    [Fact]
    public void Two_faces_that_change_places_flicker()
    {
        var patch = Assert.Single(FlickerFinder.Find([.. Enumerable.Range(0, 8).Select(i => Draw(i * 0.04, i % 2))]));
        Assert.InRange(patch.Middle.X, 72, 88);
        Assert.InRange(patch.Length, 24, 48);
    }

    [Fact]
    public void An_edge_that_moves_a_little_and_a_fade_do_not_flicker() =>
        Assert.Empty(FlickerFinder.Find([.. Enumerable.Range(0, 8).Select(i => Draw(i * 0.04, i / 8.0))]));

    [Fact]
    public void A_blade_of_grass_that_is_thinner_than_a_pixel_is_no_flicker() =>
        Assert.Empty(FlickerFinder.Find([.. Enumerable.Range(0, 8).Select(i =>
        {
            var frame = Draw(0, 0);
            for (var y = 20; y < 70; y++)
            {
                frame.Light[(y * Wide) + 40 + (y / 2)] = (byte)((y + i) % 2 == 0 ? 250 : 40);
            }
            return frame;
        })]));

    [Theory]
    [InlineData(4, false)]
    [InlineData(12, true)]
    public void Alarms_in_most_parts_of_the_picture_have_one_cause(int count, bool expected) =>
        Assert.Equal(expected, Patch.AreEverywhere(
            [.. Enumerable.Range(0, count).Select(i => new Patch(i % 4 * 40, i / 4 * 24, (i % 4 * 40) + 16, (i / 4 * 24) + 16, 1, (0, 0)))], Wide, High));

    [Fact]
    public void A_picture_with_colors_becomes_brightness() =>
        Assert.Equal([255, 0, 159], Frame.Of(3, 1, [255, 255, 255, 0, 0, 0, 0, 255, 0, 255, 0, 255]).Light);

    private static List<(int Picture, Patch Patch)> Jumps(int count, Func<int, (double Place, double Strength)> trip)
    {
        var finder = new JumpFinder();
        return [.. Enumerable.Range(0, count).SelectMany(i =>
        {
            var (place, strength) = trip(i);
            return finder.Add(Draw(place, strength)).Select(patch => (i - JumpFinder.Later, patch));
        })];
    }

    // The thing stays in the middle of the picture, and the land passes behind it.
    private static Frame Draw(double place, double strength)
    {
        var light = new byte[Wide * High];
        for (var y = 0; y < High; y++)
        {
            for (var x = 0; x < Wide; x++)
            {
                var land = Land(x + place, y);
                var isThing = x is >= 66 and < 94 && y is >= 34 and < 62;
                light[(y * Wide) + x] = (byte)Math.Round(isThing ? land + ((220 - land) * strength) : land);
            }
        }
        return new(Wide, High, light);
    }

    private static double Land(double x, int y)
    {
        var first = (int)Math.Floor(x / 4);
        var part = (x / 4) - first;
        return (Noise(first, y / 4) * (1 - part)) + (Noise(first + 1, y / 4) * part);
    }

    private static double Noise(int x, int y) => 60 + ((uint)(((x * 73_856_093) ^ (y * 19_349_663)) * 83_492_791) % 70);
}
