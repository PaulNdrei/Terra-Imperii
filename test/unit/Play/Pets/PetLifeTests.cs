using System.Numerics;
using Terra.Play.Life;
using Terra.Play.Pets;
using Xunit;

namespace Terra.Play.Tests.Pets;

/// <summary>How a dog and a cat live a day in the picture: no jump, no wall in the body, and the right place at each hour.</summary>
public class PetLifeTests
{
    private const float Step = 0.05f;

    // A house of 6 by 6 metres. Its door is at the south.
    private static readonly Vector2 Low = new(20, 20);
    private static readonly Vector2 High = new(26, 26);

    [Fact]
    public void A_pet_that_lies_sits_before_it_gets_up_and_goes()
    {
        var habit = new PetHabit(PetKinds.Of(PetKind.WatchDog), Turns);
        habit.Begin(PetWish.Rest);
        List<Act> acts = [habit.Act];
        for (var i = 0; i < 200; i++)
        {
            habit.Live(PetWish.Rest, goes: true, 1, 0.05f, Step);
            if (habit.Act != acts[^1])
            {
                acts.Add(habit.Act);
            }
        }
        Assert.Equal([Act.Rest, Act.StandUp, Act.Sit, Act.GetUp, Act.Stand, Act.Walk], acts);
    }

    [Theory]
    [InlineData(0.8f, Act.Walk)]
    [InlineData(2.4f, Act.Trot)]
    [InlineData(5, Act.Gallop)]
    public void A_dog_changes_its_gait_with_its_speed(float speed, Act act)
    {
        var body = new PetBody(PetKinds.Of(PetKind.WatchDog), Turns);
        body.Place(new(Vector3.Zero), 0, PetWish.Stand);
        body.Way.Add(new(new(0, 0, 100)));
        for (var i = 0; i < 80; i++)
        {
            body.Live(PetWish.Stand, speed, Step);
        }
        Assert.Equal(act, body.Habit.Act);
    }

    [Fact]
    public void A_way_goes_around_a_house_and_not_through_it()
    {
        var (from, to) = (new Vector2(23, 15), new Vector2(23, 30));
        var way = PetWay.Find(from, to, IsFree)!;
        Assert.Equal(to, way[^1]);
        var at = from;
        foreach (var corner in way)
        {
            Assert.True(PetWay.IsStraight(at, corner, IsFree));
            at = corner;
        }
        Assert.Null(PetWay.Find(from, new(23, 23), IsFree));
    }

    [Fact]
    public void A_dog_goes_behind_its_friend_waits_there_and_sits()
    {
        var game = new Game(PetKind.WatchDog, new DogRun());
        var walked = new Vector2(30, 23);
        game.People[7] = new(7, On(walked), false, false, true, false);
        game.Begin(10);
        for (var i = 0; i < 400; i++)
        {
            walked += new Vector2(1.4f * Step, 0);
            game.People[7] = game.People[7] with { At = On(walked) };
            game.Live(10);
            // At first it sits in the way, and it needs a moment to get up.
            Assert.InRange(Vector2.Distance(game.Body.Flat, walked), i < 40 ? 0 : 0.6f, 4);
        }
        Assert.True(game.Body.At.X > 50);
        game.Run(10, 6);
        Assert.Equal(Act.Sit, game.Body.Habit.Act);
        game.Run(10, 15);
        Assert.Equal(Act.Rest, game.Body.Habit.Act);
    }

    [Fact]
    public void A_dog_waits_outside_of_the_work_and_sleeps_at_the_fire_of_its_home()
    {
        var game = new Game(PetKind.HouseDog, new DogRun());
        game.People[7] = new(7, On(new(40, 23)), false, false, false, false);
        game.Begin(10);
        var waits = game.Body.Flat;
        game.People[7] = game.People[7] with { IsInside = true, At = On(new(44, 23)) };
        game.Run(10, 30);
        Assert.Equal(waits, game.Body.Flat);

        game.People[7] = new(7, On(new(23, 23)), true, true, false, false);
        game.Run(22, 60);
        Assert.Equal(new Vector2(23, 23), game.Body.Flat);
        Assert.True(game.Body.OnFloor);
        Assert.Equal(Act.Rest, game.Body.Habit.Act);

        // In the morning it comes out with the first one of its family.
        var walked = new Vector2(23, 28);
        for (var i = 0; i < 500; i++)
        {
            walked += new Vector2(0, 1.2f * Step);
            game.People[7] = new(7, On(walked), false, false, true, false);
            game.Live(8);
        }
        Assert.InRange(Vector2.Distance(game.Body.Flat, walked), 0.35f, 4);
    }

    [Fact]
    public void A_dog_barks_at_a_stranger_and_greets_a_friend_who_was_away()
    {
        var game = new Game(PetKind.WatchDog, new DogRun());
        game.People[7] = new(7, On(new(40, 23)), false, false, false, false);
        game.People[8] = new(8, On(new(41, 23)), false, false, false, false);
        game.Begin(10);
        game.Run(10, 3);
        game.Strangers.Add(new(90, On(new(44, 26)), false, false, true, false));
        Assert.Contains(Act.Bark, game.Run(10, 6));
        game.Strangers.Clear();
        game.People[8] = game.People[8] with { At = On(new(80, 23)) };
        game.Run(10, 60);
        game.People[8] = game.People[8] with { At = On(new(41, 23)) };
        Assert.Contains(Act.Greet, game.Run(10, 6));
    }

    [Fact]
    public void A_hand_gets_an_answer()
    {
        var game = new Game(PetKind.Cat, new CatRun());
        game.Begin(6.5);
        game.Run(6.5, 1);
        game.Mind.Answer(new(23, 30), 3);
        Assert.Contains(Act.Greet, game.Run(6.5, 5));
    }

    [Theory]
    [InlineData(1.6f)]
    [InlineData(1.0f)]
    public void It_comes_to_the_hand_and_looks_at_the_person(float apart)
    {
        var game = new Game(PetKind.WatchDog, new DogRun());
        game.Begin(12);
        game.Run(12, 1);
        var friend = game.Body.Flat + new Vector2(apart, 0);
        game.Mind.Answer(friend, 4);
        game.Run(12, 4);
        Assert.True(game.Mind.IsAnswering);
        Assert.Equal(PetKinds.Of(PetKind.WatchDog).Hand, Vector2.Distance(friend, game.Body.Flat), 0.15f);
        var way = Vector2.Normalize(friend - game.Body.Flat);
        Assert.True(Vector2.Dot(way, new(MathF.Sin(game.Body.Heading), MathF.Cos(game.Body.Heading))) > 0.9f);
        game.Run(12, 6);
        Assert.False(game.Mind.IsAnswering);
    }

    [Fact]
    public void A_cat_lies_on_a_wall_in_the_day_creeps_at_dusk_and_sleeps_at_home()
    {
        var game = new Game(PetKind.Cat, new CatRun());
        game.Begin(12);
        Assert.Equal(2, game.Body.At.Y);
        var acts = game.Run(12, 600);
        Assert.Contains(Act.Wash, acts);
        Assert.Contains(Act.Rest, acts);
        Assert.Contains(Act.Jump, acts);
        Assert.Contains(Act.Creep, game.Run(19, 120));
        game.Run(23, 120);
        Assert.Equal(new Vector2(23, 23), game.Body.Flat);
        Assert.Equal(Act.Rest, game.Body.Habit.Act);
    }

    // Across the wall, half of the body would lie in the air.
    [Fact]
    public void A_cat_that_climbed_up_lies_along_the_wall()
    {
        var game = new Game(PetKind.Cat, new CatRun());
        game.Begin(6.5);
        var times = 0;
        for (var i = 0; i < 40_000; i++)
        {
            game.Live(12);
            if (game.Mind.IsHigh && game.Body.Habit.Act is Act.Rest or Act.Sit or Act.Wash && game.Body.At.Y == 2)
            {
                times++;
                Assert.True(Math.Abs(MathF.Cos(game.Body.Heading)) > 0.97f, $"It lies to {game.Body.Heading}");
            }
        }
        Assert.True(times > 100);
    }

    [Fact]
    public void A_cat_whose_family_moves_leaves_the_old_wall_on_its_own_feet()
    {
        var game = new Game(PetKind.Cat, new CatRun());
        game.Begin(12);
        Assert.Equal(5, game.Mind.Building);
        game.Move(6);
        game.Run(12, 5);
        Assert.Equal((2, 5), (game.Body.At.Y, game.Mind.Building));
        game.Run(12, 600);
        game.Run(23, 120);
        Assert.Equal(6, game.Mind.Building);
    }

    [Fact]
    public void A_cat_reaches_the_top_of_a_wall_by_a_box_and_not_the_wall_alone()
    {
        // A wall that is 2.6 m high, and a box of 1.2 m beside it.
        var wall = Box(new(0, 0, 0), new(4, 2.6f, 0.6f));
        Assert.Empty(new ClimbMap(wall, []).Perches);
        var map = new ClimbMap([.. wall, .. Box(new(0, 0, 0.7f), new(1.4f, 1.2f, 1.7f))], []);
        var top = map.Perches[0];
        Assert.Equal(2.6f, top.Top.At.Y, 2);
        Assert.Equal(2, top.Up.Count(spot => spot.Jump));
        Assert.Equal(Vector2.UnitX, top.Side);

        // A roof over it goes away when the player looks inside, so no cat is there.
        Assert.DoesNotContain(new ClimbMap([.. wall, .. Box(new(0, 0, 0.7f), new(1.4f, 1.2f, 1.7f))], Box(new(0, 2.7f, 0), new(4, 3, 0.6f))).Perches, perch => perch.Top.At.Y > 2);
    }

    private static Turn Turns(Act act) => act switch
    {
        Act.Walk => new(0.8f, 0.6f),
        Act.Trot => new(0.45f, 0.9f),
        Act.Gallop => new(0.4f, 1.6f),
        Act.Creep => new(1.1f, 0.25f),
        Act.Jump => new(0.9f),
        Act.Stand or Act.Sit or Act.Rest => new(6),
        Act.Wash => new(5),
        _ => new(1),
    };

    private static Vector3 On(Vector2 at) => new(at.X, 0, at.Y);

    private static bool IsFree(Vector2 at) => at.X < Low.X - 0.3f || at.Y < Low.Y - 0.3f || at.X > High.X + 0.3f || at.Y > High.Y + 0.3f;

    private static bool IsWall(Vector2 at) => at.X > Low.X && at.Y > Low.Y && at.X < High.X && at.Y < High.Y;

    private static List<Vector3> Box(Vector3 low, Vector3 high)
    {
        Vector3 At(int i) => new((i & 1) == 0 ? low.X : high.X, (i & 2) == 0 ? low.Y : high.Y, (i & 4) == 0 ? low.Z : high.Z);
        return [.. ((int[])[2, 3, 7, 2, 7, 6, 0, 1, 3, 0, 3, 2, 4, 5, 7, 4, 7, 6, 0, 4, 6, 0, 6, 2, 1, 5, 7, 1, 7, 3]).Select(At)];
    }

    private interface IRun
    {
        PetMind Make(PetBody body, PetKindRow kind);
    }

    private sealed class DogRun : IRun
    {
        public PetMind Make(PetBody body, PetKindRow kind) => new DogMind(body, kind, new Random(1));
    }

    private sealed class CatRun : IRun
    {
        public PetMind Make(PetBody body, PetKindRow kind) => new CatMind(body, kind, new Random(1));
    }

    /// <summary>The picture of one pet. In each step it proves that nothing jumps and that no wall is in the body.</summary>
    private sealed class Game
    {
        private PetHouse _house = new(5, new(new(23, 0, 27)), [new(new(23, 0.1f, 25.5f), true), new(new(23, 0.1f, 23), true)],
            [new(new(new(18.5f, 0, 23)), [new(new(19.6f, 1.2f, 23), true, true), new(new(20.2f, 2, 23), true, true)], Vector2.UnitY, 5)]);

        public Game(PetKind kind, IRun run)
        {
            Body = new(PetKinds.Of(kind), Turns);
            Mind = run.Make(Body, PetKinds.Of(kind));
        }

        public PetBody Body { get; }

        public PetMind Mind { get; }

        public Dictionary<int, PetPerson> People { get; } = [];

        public List<PetPerson> Strangers { get; } = [];

        // The new house stands where the old one did, so the ways are the same.
        public void Move(int home) => _house = _house with { Id = home };

        public void Begin(double hour) => Mind.Begin(Scene(hour));

        public void Live(double hour)
        {
            var before = Body.At;
            Mind.Live(Scene(hour), Step);
            Assert.False(Mind.IsLost);
            Assert.InRange(Vector3.Distance(before, Body.At), 0, 7 * Step);
            Assert.True(Body.OnFloor || !IsWall(Body.Flat), $"In a wall at {Body.At}");
        }

        public HashSet<Act> Run(double hour, float seconds)
        {
            HashSet<Act> acts = [];
            for (var i = 0; i < seconds / Step; i++)
            {
                Live(hour);
                acts.Add(Body.Habit.Act);
            }
            return acts;
        }

        private PetScene Scene(double hour) => new(hour, _house, [.. People.Values], Strangers, IsFree, _ => 0);
    }
}
