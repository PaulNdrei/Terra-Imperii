using Terra.Play.Time;
using Terra.Sim;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Orders;
using Terra.Sim.Tests;
using Xunit;

namespace Terra.Play.Tests;

public sealed class ClockTests
{
    private sealed class East(int millimetres = 100, Action? work = null) : ISystem
    {
        public void Tick(World world)
        {
            work?.Invoke();
            foreach (var (entity, at) in world.All<Position>())
            {
                world.Set(entity, at with { X = at.X + millimetres });
            }
        }
    }

    private static (World World, Entity Walker) Walk()
    {
        var world = new World(1, []);
        var walker = world.Create();
        world.Set(walker, new Position(0, 0));
        return (world, walker);
    }

    private static float Seen(GameClock clock, Entity walker) =>
        float.Lerp(clock.Before.Get<Position>(walker).X, clock.Shown.Get<Position>(walker).X, clock.Blend);

    [Theory]
    [InlineData(1, 10)]
    [InlineData(4, 40)]
    public void A_second_has_ten_ticks_at_each_picture_rate(int speed, int ticks)
    {
        foreach (var frames in (int[])[7, 60])
        {
            var (world, _) = Walk();
            using var clock = new GameClock(world, [new East()], false) { Speed = speed };
            for (var i = 0; i < frames * 3; i++)
            {
                clock.Update(1.0 / frames);
            }
            Assert.InRange(clock.Shown.Now, (ticks * 3) - 3, ticks * 3);
        }
    }

    [Fact]
    public void A_walker_moves_a_little_in_each_picture()
    {
        var (world, walker) = Walk();
        using var clock = new GameClock(world, [new East()], false);
        for (var i = 0; i < 60; i++)
        {
            clock.Update(1 / 60.0);
        }
        var last = Seen(clock, walker);
        for (var i = 0; i < 60; i++)
        {
            clock.Update(1 / 60.0);
            var now = Seen(clock, walker);
            Assert.InRange(now - last, 8, 25);
            last = now;
        }
    }

    [Fact]
    public void A_slow_tick_never_stops_the_picture()
    {
        var (world, _) = Walk();
        using var hold = new ManualResetEventSlim();
        using var clock = new GameClock(world, [new East(work: () => hold.Wait(5_000))]);
        clock.Update(0.02);
        Assert.Equal(0, clock.Shown.Now);
        hold.Set();
        SpinWait.SpinUntil(() => clock.Update(0.02) && clock.Shown.Now > 0, 5_000);
        Assert.True(clock.Shown.Now > 0);
    }

    [Fact]
    public void The_picture_stays_smooth_while_each_tick_takes_two_tenths_of_a_second()
    {
        var (world, walker) = Walk();
        using var clock = new GameClock(world, [new East(work: () => Thread.Sleep(200))]);
        var watch = System.Diagnostics.Stopwatch.StartNew();
        var (slowest, last) = (0.0, 0f);
        while (watch.Elapsed.TotalSeconds < 1.5)
        {
            var before = watch.Elapsed.TotalMilliseconds;
            clock.Give(new LeaveJob(walker.Id));
            clock.Update(0.016);
            var place = Seen(clock, walker);
            slowest = Math.Max(slowest, watch.Elapsed.TotalMilliseconds - before);

            // The walker can wait for the rules, but never goes back.
            Assert.True(place >= last);
            last = place;
            Thread.Sleep(10);
        }
        Assert.True(clock.Shown.Now >= 3);
        Assert.True(slowest < 50, $"One picture waited {slowest:F0} ms.");
    }

    [Fact]
    public void An_order_during_a_pause_reaches_the_screen_and_no_time_passes()
    {
        var town = new SmallTown();
        using var clock = new GameClock(town.World, GameRules.Systems(), false) { IsPaused = true };
        clock.Give(new PlaceBuilding(BuildingType.Hut, 20, 20, 0));
        clock.Update(1);
        Assert.Equal(0, clock.Shown.Now);
        Assert.Single(clock.Shown.All<PendingOrder>());
        clock.IsPaused = false;
        clock.Update(1);
        Assert.Single(clock.Shown.All<Site>());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void An_error_in_the_rules_stops_the_time_and_not_the_program(bool hasThread)
    {
        var (world, _) = Walk();
        using var clock = new GameClock(world, [new East(work: () => throw new NotSupportedException())], hasThread);
        for (var i = 0; i < 500 && clock.Failure is null; i++)
        {
            clock.Update(0.01);
            Thread.Sleep(hasThread ? 5 : 0);
        }
        Assert.IsType<NotSupportedException>(clock.Failure);
        Assert.False(clock.Update(1));
        Assert.Equal(0, clock.Shown.Now);
    }
}
