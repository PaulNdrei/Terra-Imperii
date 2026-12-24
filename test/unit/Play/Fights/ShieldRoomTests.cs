using System.Numerics;
using Terra.Play.Direct;
using Terra.Sim.Citizens;
using Terra.Sim.Combat;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Tests.Combat;
using Xunit;

namespace Terra.Play.Tests.Fights;

// The body on the screen goes before the rules, so it needs the same room to the shield of an enemy.
public sealed class ShieldRoomTests
{
    private readonly Arena _arena = new();

    [Theory]
    [InlineData(1_000)]
    [InlineData(1_400)]
    [InlineData(1_800)]
    public void A_blow_of_the_player_keeps_the_shields_out_of_each_other(int apart)
    {
        var me = _arena.Puppet(60_000, 60_000, 0, Good.Sword, Good.Shield);
        var foe = _arena.Puppet(60_000 + apart, 60_000, _arena.Them, Good.Sword, Good.Shield);
        var hand = new FightHand(_arena.World, me.Id);
        for (var i = 0; i < 4; i++)
        {
            var blow = hand.Strike(new(60, 60), new(1, 0)).Blow!;
            Assert.InRange(((60_000 + apart) / 1000f) - (blow.From?.X ?? 60), 1.39f, 1.5f);

            // From there, the weapon still meets the body.
            Assert.InRange(AttackTimes.Miss(Weapons.Of(_arena.World.Get<Hands>(me)), (Attack)blow.Act.Amount, 1_400), 0, 200);
        }
        Assert.True(_arena.World.Has<Hands>(foe));
    }

    [Fact]
    public void The_body_on_the_screen_stops_before_the_shield_of_an_enemy()
    {
        var me = _arena.Puppet(57_000, 60_000, 0, Good.Sword, Good.Shield);
        _arena.Puppet(60_000, 60_000, _arena.Them, Good.Sword, Good.Shield);
        var puppet = new Puppet(_arena.World, me.Id);
        for (var i = 0; i < 200; i++)
        {
            // The rules follow at once here.
            puppet.Update(new(1, 0), 1 / 60f, puppet.Place);
        }
        Assert.InRange(60 - puppet.Place.X, 1.39f, 1.42f);
    }
}
