using Terra.Sim.Actions;
using Terra.Sim.Cities;
using Terra.Sim.Combat;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Xunit;

namespace Terra.Sim.Tests.Combat;

// A shield is a thing with a front. Without room, the shields of two enemies stand in each other.
public sealed class RoomTests
{
    private readonly Arena _arena = new();

    private World World => _arena.World;

    private int Apart(Entity a, Entity b) => Aim.Apart(World.Get<Position>(a), World.Get<Position>(b));

    [Theory]
    [InlineData(Good.Shield, Good.Shield, 1_400)]
    [InlineData(Good.Shield, Good.None, 700)]
    [InlineData(Good.None, Good.None, 700)]
    public void Nobody_walks_or_jumps_into_an_enemy_or_the_shield_of_an_enemy(Good mine, Good other, int room)
    {
        var me = _arena.Puppet(57_000, 60_000, 0, Good.Sword, mine);
        var foe = _arena.Puppet(60_000, 60_000, _arena.Them, Good.Sword, other);
        _arena.Start(me, Act.StrideTo(new(60_000, 60_000)));
        _arena.Town.Run(40);
        Assert.InRange(Apart(me, foe), room, room + 5);
        _arena.Start(me, Act.Dodge(new(66_000, 60_000)));
        _arena.Town.Run(10);
        Assert.InRange(Apart(me, foe), room, room + 5);

        // Past the enemy, the feet go around.
        _arena.Start(me, Act.StrideTo(new(63_000, 60_900)));
        _arena.Town.Run(80);
        Assert.True(World.Get<Position>(me).X > 62_000);

        // Who stands too near can always go out.
        World.Set(me, new Position(59_800, 60_000));
        _arena.Start(me, Act.StrideTo(new(57_000, 60_000)));
        _arena.Town.Run(40);
        Assert.Equal(new Position(57_000, 60_000), World.Get<Position>(me));
    }

    [Fact]
    public void In_peace_and_between_friends_nobody_is_in_the_way()
    {
        foreach (var arena in new[] { new Arena(isWar: false), _arena })
        {
            var me = arena.Puppet(57_000, 60_000, 0, Good.Sword, Good.Shield);
            arena.Puppet(60_000, 60_000, arena == _arena ? 0 : arena.Them, Good.Sword, Good.Shield);
            arena.Start(me, Act.StrideTo(new(60_000, 60_000)));
            arena.Town.Run(40);
            Assert.Equal(new Position(60_000, 60_000), arena.World.Get<Position>(me));
        }
    }

    [Theory]
    [InlineData(Good.Sword)]
    [InlineData(Good.Spear)]
    public void Two_soldiers_with_shields_fight_with_room_between_them(Good weapon)
    {
        var me = _arena.Person(60_000, 60_000, 0, weapon, Good.Shield, 6_000);
        var foe = _arena.Person(68_000, 60_000, _arena.Them, Good.Sword, Good.Shield, 6_000);
        _arena.Duty(me, DutyKind.Attack, foe.Id, new([]));
        _arena.Duty(foe, DutyKind.Attack, me.Id, new([]), _arena.Them);
        var least = int.MaxValue;
        for (var i = 0; i < 900 && _arena.Alive([me, foe]) == 2; i++)
        {
            _arena.Town.Run(1);
            // Who runs away looks for no room.
            least = _arena.Alive([me, foe]) == 2 && World.All<Flight>().Count == 0 ? Math.Min(least, Apart(me, foe)) : least;
        }
        // Both can take the last step in the same tick.
        Assert.InRange(least, 1_250, 1_600);
        Assert.True(_arena.Health(me) + _arena.Health(foe) < 1_900);
    }

    // The winner went to a place of a group, through the shield of the one who gave up.
    [Theory]
    [InlineData(61_000)]
    [InlineData(62_300)]
    [InlineData(63_700)]
    public void After_the_win_the_soldier_stays_and_the_beaten_one_runs_around(int x)
    {
        var me = _arena.Person(x, 61_000, 0, Good.Sword, Good.Shield, 6_000);
        var foe = _arena.Person(x + 1_400, 61_000, _arena.Them, Good.Sword, Good.Shield);
        _arena.Duty(me, DutyKind.Attack, foe.Id, new([]));
        var at = World.Get<Position>(me);
        // The way home of the beaten one goes through the winner.
        var hut = _arena.Town.Building(Terra.Sim.Buildings.BuildingType.Hut, 12, 28);
        Ownership.Give(World, hut, _arena.Them);
        World.Set(foe, new Terra.Sim.Homes.Resident(hut.Id));
        World.Set(foe, World.Get<Terra.Sim.Living.Needs>(foe) with { Health = 200 });
        Wounds.Hurt(World, foe, 20);
        World.Remove<Duty>(foe);
        Fear.Run(World, foe);
        for (var i = 0; i < 80; i++)
        {
            _arena.Town.Run(1);
            Assert.InRange(Apart(me, foe), 1_250, int.MaxValue);
        }
        Assert.Equal(DutyKind.Defend, World.Get<Duty>(me).Kind);
        Assert.InRange(Aim.Apart(at, World.Get<Position>(me)), 0, 1_500);
        Assert.True(World.Get<Position>(foe).X < x - 3_000);
    }
}
