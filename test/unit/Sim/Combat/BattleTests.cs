using Terra.Sim.Actions;
using Terra.Sim.Citizens;
using Terra.Sim.Combat;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Living;
using Terra.Sim.Orders;
using Terra.Sim.Saves;
using Terra.Sim.Terrain;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests.Combat;

// Soldiers who decide for themselves.
public sealed class BattleTests(ITestOutputHelper output)
{
    private const int Second = World.TicksPerSecond;

    // One fight can be lucky, so some fights together show the rule.
    [Fact]
    public void A_fight_of_five_against_five_takes_less_than_a_minute_and_leaves_people_alive()
    {
        List<int> times = [];
        var alive = 0;
        for (var i = 0; i < 9; i++)
        {
            var arena = new Arena();
            for (var skip = 0; skip < i; skip++)
            {
                arena.World.Random.Next(9);
            }
            var (ours, theirs) = arena.Rows(5);
            arena.Town.Until(() => ours.Concat(theirs).Any(person => arena.Health(person) < 1_000), 30 * Second);
            var start = arena.World.Now;
            arena.Town.Until(() => !ours.Any(arena.Stands) || !theirs.Any(arena.Stands), 90 * Second);
            times.Add((int)(arena.World.Now - start) / Second);
            alive += arena.Alive(ours) + arena.Alive(theirs);
        }
        times.Sort();
        output.WriteLine($"{string.Join(" ", times)} s, {alive} of 90 alive");
        Assert.InRange(times[4], 20, 40);
        Assert.InRange(alive, 60, 88);
    }

    [Fact]
    public void A_battle_of_sixty_gives_the_same_state_twice_and_after_a_load_in_the_middle()
    {
        World Battle()
        {
            var arena = new Arena(size: 72);
            arena.Rows(30);
            arena.Town.Run(15 * Second);
            return arena.World;
        }
        var (one, two) = (Battle(), Battle());
        Assert.Contains(one.All<Needs>(), item => item.Component.Health < 1_000);
        Assert.Equal(one.StateHash(), two.StateHash());
        var again = SaveFile.Read(SaveFile.Write(one, new SaveHeader { City = 1 }, []), GameRules.Systems());
        for (var i = 0; i < 20 * Second; i++)
        {
            one.Tick();
            two.Tick();
            again.Tick();
        }
        Assert.Equal(one.StateHash(), two.StateHash());
        Assert.Equal(one.StateHash(), again.StateHash());
        Assert.InRange(one.All<Citizen>().Count, 20, 59);
    }

    [Fact]
    public void Fighters_do_not_stand_in_one_place()
    {
        var arena = new Arena();
        var foe = arena.Puppet(64_000, 80_000, arena.Them);
        World(foe, 1_000);
        var ours = Enumerable.Range(0, 5).Select(_ => arena.Person(64_000, 66_000, 0, Good.Sword)).ToArray();
        foreach (var person in ours)
        {
            OrderSystem.Give(arena.World, new StartDuty(person.Id, DutyKind.Attack, foe.Id, new([])));
        }
        for (var i = 0; i < 12 * Second; i++)
        {
            World(foe, 1_000);
            arena.World.Tick();
        }
        Assert.InRange(ours.Select(person => arena.World.Get<Position>(person)).Select(at => (at.X / 500, at.Z / 500)).Distinct().Count(), 4, 5);

        void World(Entity person, int health) => arena.World.Set(person, Needs.Fresh with { Health = health, Food = 900 });
    }

    // The body in the middle of an automatic blow gets a copy that a player leads. The rest of the blow is the same.
    [Fact]
    public void A_soldier_does_the_same_harm_as_a_person_under_direct_control_with_the_same_deed()
    {
        var arena = new Arena();
        var me = arena.Person(60_000, 60_000, 0, Good.Spear, practice: 5_000);
        var foe = arena.Puppet(61_900, 60_000, arena.Them);
        arena.Duty(me, DutyKind.Attack, foe.Id, new([]));
        arena.Town.Until(() => arena.World.TryGet<Doing>(me, out var now) && now.Act.Deed == Deed.Strike, 200);
        var world = SaveFile.Read(SaveFile.Write(arena.World, new SaveHeader { City = 1 }, []), GameRules.Systems());
        world.Remove<Duty>(me);
        world.Remove<Doing>(me);
        world.Remove<Fighter>(me);
        world.Set(me, new Controlled());
        Assert.Equal(Refusal.None, ActionRules.Start(world, me, arena.World.Get<Doing>(me).Act));
        for (var i = 0; i < 10; i++)
        {
            world.Tick();
            arena.World.Tick();
        }
        Assert.InRange(arena.Health(foe), 1, 999);
        Assert.Equal(arena.Health(foe), world.Get<Needs>(foe).Health);
    }

    [Fact]
    public void A_person_with_much_practice_wins_most_fights()
    {
        var wins = 0;
        for (var i = 0; i < 12; i++)
        {
            var arena = new Arena();
            for (var skip = 0; skip < i; skip++)
            {
                arena.World.Random.Next(9);
            }
            var (me, foe) = (arena.Person(60_000, 60_000, 0, Good.Sword, practice: 20_000), arena.Person(66_000, 60_000, arena.Them, Good.Sword));
            arena.Duty(me, DutyKind.Attack, foe.Id, new([]));
            arena.Duty(foe, DutyKind.Attack, me.Id, new([]), arena.Them);
            arena.Town.Until(() => !arena.Stands(me) || !arena.Stands(foe), 120 * Second);
            wins += arena.Health(me) > arena.Health(foe) ? 1 : 0;
        }
        Assert.InRange(wins, 9, 12);
    }

    [Fact]
    public void One_against_four_runs_and_nobody_goes_after_a_person_who_runs()
    {
        var arena = new Arena();
        var me = arena.Person(60_000, 60_000, 0, Good.Sword);
        arena.Duty(me, DutyKind.Defend, 0, Arena.Point(30, 30));
        var foes = Enumerable.Range(0, 4).Select(i => arena.Person(66_000, 57_000 + (i * 2_000), arena.Them, Good.Sword)).ToArray();
        foreach (var foe in foes)
        {
            arena.Duty(foe, DutyKind.Defend, 0, Arena.Point(33, 30), arena.Them);
        }
        arena.Town.Until(() => arena.World.Has<Flight>(me), 100);
        Assert.False(arena.Stands(me));
        var health = arena.Health(me);
        Assert.True(health > 0);
        arena.Town.Run(150);
        Assert.InRange(arena.Health(me), health - 200, 1_000);
        arena.Town.Until(() => !arena.World.Has<Flight>(me), 200 * Second);
    }

    [Fact]
    public void Soldiers_of_two_cities_with_no_war_leave_each_other_in_peace()
    {
        var arena = new Arena(isWar: false);
        var (ours, theirs) = arena.Rows(5, 4);
        arena.Town.Run(30 * Second);
        Assert.All(ours.Concat(theirs), person => Assert.Equal(1_000, arena.Health(person)));
    }
}
