using System.Numerics;
using Terra.Play.Life;
using Xunit;

namespace Terra.Play.Tests;

/// <summary>An animal that runs away is only gone when nobody sees it go.</summary>
public sealed class FlightTests
{
    private const float Step = 0.05f;

    [Fact]
    public void In_sight_it_stays_whole_and_then_fades()
    {
        var flight = new Flight();
        flight.Start();
        Follow(flight, 10, 60);
        Assert.Equal(1, flight.Shown);
        Assert.False(flight.IsOver);
        Follow(flight, 4.8f, 60);
        Assert.InRange(flight.Shown, 0.1f, 0.9f);
        Follow(flight, 2, 60);
        Assert.True(flight.IsOver);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    public void Outside_of_the_picture_or_very_far_it_is_soon_gone(float pixels)
    {
        var flight = new Flight();
        flight.Start();
        Follow(flight, 1, pixels);
        Assert.True(flight.IsOver);
        Assert.Equal(0, flight.Shown);
    }

    [Fact]
    public void A_calm_animal_never_goes()
    {
        var flight = new Flight();
        flight.Hide();
        Follow(flight, 60, 0);
        Assert.False(flight.IsOver);
        Assert.Equal(1, flight.Shown);
    }

    [Fact]
    public void Before_a_house_it_fades_at_once_and_a_new_herd_is_whole()
    {
        var flight = new Flight();
        flight.Start();
        flight.Hide();
        Follow(flight, 1, 60);
        Assert.InRange(flight.Shown, 0.1f, 0.6f);
        Follow(flight, 1, 60);
        Assert.True(flight.IsOver);
        flight.Start();
        Assert.False(flight.Runs);
        flight.Reset();
        Assert.Equal((false, 1), (flight.IsOver, flight.Shown));
    }

    [Fact]
    public void It_runs_straight_away_or_along_the_water()
    {
        Assert.Equal(Vector2.UnitX, Flight.Way(Vector2.Zero, Vector2.UnitX, _ => true));
        var beside = Flight.Way(Vector2.Zero, Vector2.UnitX, at => at.X < 9);
        Assert.NotNull(beside);
        Assert.InRange(beside.Value.X * 27, -30, 9);
        Assert.Null(Flight.Way(Vector2.Zero, Vector2.UnitX, _ => false));
    }

    private static void Follow(Flight flight, float seconds, float pixels)
    {
        for (var time = 0f; time < seconds; time += Step)
        {
            flight.Follow(Step, pixels);
        }
    }
}
