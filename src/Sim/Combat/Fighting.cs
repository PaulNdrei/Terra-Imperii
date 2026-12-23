using Terra.Sim.Actions;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Living;

namespace Terra.Sim.Combat;

/// <summary>A person who fights now, or did a moment ago.</summary>
/// <param name="Breath">The breath at the tick <paramref name="At"/>, from 0 to 1,000. Ask <see cref="Fighting.Breath"/>.</param>
/// <param name="At">The tick of the last change.</param>
/// <param name="BusyUntil">Before this tick, the person can do nothing else: a blow must end first.</param>
public sealed record Fighter(int Breath, long At, long BusyUntil);

/// <summary>What a body can do in a fight. A player and the automatic fighter ask the same methods.</summary>
public static class Fighting
{
    public const int FullBreath = 1_000;
    private const int DodgeEffort = 200;

    /// <summary>With less sleep than this, a person starts a fight with less breath.</summary>
    private const int Rested = 500;

    /// <summary>The time in a dodge in which nothing hits. At its end the person stands again.</summary>
    private const int SafeMilliseconds = 400;

    private const int Tick = 1_000 / World.TicksPerSecond;

    /// <summary>The person is in the middle of a blow or a dodge, or shakes from a heavy wound.</summary>
    public static bool IsBusy(World world, Entity person) => world.TryGet<Fighter>(person, out var fighter) && fighter.BusyUntil > world.Now;

    /// <summary>The breath now. It comes back by itself, faster for a fit body. A tired person never has all of it.</summary>
    public static int Breath(World world, Entity person)
    {
        var most = MostBreath(world, person);
        if (!world.TryGet<Fighter>(person, out var fighter))
        {
            return most;
        }
        var citizen = world.Get<Citizen>(person);
        var each = (4 + (citizen.Fitness / 12)) * Body.Vigor(citizen, world.Now) / 100;
        return (int)Math.Min(most, fighter.Breath + ((world.Now - fighter.At) * each));
    }

    /// <summary>The health that a blow of this person takes now, before luck, a shield and the skill of the other one.</summary>
    public static int Power(World world, Entity person)
    {
        var citizen = world.Get<Citizen>(person);
        var power = Weapons.Of(world.Get<Hands>(person)).Power * (60 + (citizen.Strength * 4 / 5)) / 100;
        power = power * Body.Vigor(citizen, world.Now) / 100;
        power = power * (100 + (Level(world, person) / 20)) / 100;
        return power * (50 + (Breath(world, person) / 20)) / 100;
    }

    /// <summary>From 0 to 999.</summary>
    public static int Level(World world, Entity person) => world.Get<Skills>(person).Level(Skill.Fighting);

    internal static Refusal Check(World world, Entity person, Act act, Position from)
    {
        if (!Body.IsAdult(world.Get<Citizen>(person), world.Now))
        {
            return Refusal.TooYoung;
        }
        if (act.Place is null || act.Place == from)
        {
            return Refusal.WrongPlace;
        }
        var hands = world.Get<Hands>(person);
        if (act.Deed == Deed.Guard)
        {
            return hands.HasShield ? Refusal.None : Refusal.HandsEmpty;
        }
        if (hands.Load != Good.None && hands.Weapon == Good.None)
        {
            return Refusal.HandsFull;
        }
        // In the middle of the movement, the breath is already gone.
        var isNew = !IsBusy(world, person);
        if (act.Deed == Deed.Dodge)
        {
            return isNew && Breath(world, person) < DodgeEffort ? Refusal.OutOfBreath : Refusal.None;
        }
        var weapon = Weapons.Of(hands);
        if (!weapon.Attacks.Contains((Attack)act.Amount))
        {
            return Refusal.WrongPlace;
        }
        if (act.Target != 0 && Targets.Check(world, person, new(act.Target)) is not Refusal.None and var reason)
        {
            return reason;
        }
        return isNew && Breath(world, person) < weapon.Effort ? Refusal.OutOfBreath : Refusal.None;
    }

    internal static int Ticks(Act act) => act.Deed switch
    {
        Deed.Guard => act.Amount,
        Deed.Dodge => TicksFor(AttackTimes.DodgeMilliseconds),
        _ => TicksFor(AttackTimes.Of((Attack)act.Amount).Total),
    };

    internal static void Begin(World world, Entity person, Act act)
    {
        if (act.Deed is Deed.Strike or Deed.Dodge)
        {
            var effort = act.Deed == Deed.Dodge ? DodgeEffort : Weapons.Of(world.Get<Hands>(person)).Effort;
            Spend(world, person, effort, Ticks(act));
        }
    }

    /// <summary>Takes breath, and keeps the person busy for some ticks. A longer time from before stays.</summary>
    internal static void Spend(World world, Entity person, int breath, int ticks = 0)
    {
        var before = world.TryGet<Fighter>(person, out var fighter) ? fighter.BusyUntil : 0;
        world.Set(person, new Fighter(Math.Max(0, Breath(world, person) - breath), world.Now, Math.Max(before, world.Now + ticks)));
    }

    /// <summary>
    /// The weapon arrives in this tick. The times are milliseconds from the start of the attack, so nothing adds up a
    /// rounding.
    /// </summary>
    internal static bool Hits(World world, Doing doing) =>
        doing.Act.Deed == Deed.Strike && world.Now - doing.Since == TicksFor(AttackTimes.Of((Attack)doing.Act.Amount).WindUp);

    internal static bool IsAway(World world, Entity person) =>
        world.TryGet<Doing>(person, out var doing) && doing.Act.Deed == Deed.Dodge && (world.Now - doing.Since) * Tick < SafeMilliseconds;

    private static int TicksFor(int milliseconds) => (milliseconds + Tick - 1) / Tick;

    /// <summary>The breath after a long rest.</summary>
    internal static int MostBreath(World world, Entity person)
    {
        if (!world.TryGet<Needs>(person, out var needs))
        {
            return FullBreath;
        }
        var sleep = Math.Min(needs.Sleep, Rested) * FullBreath / Rested;
        // Half of the breath stays, else a tired person could not even lift the weapon.
        return (FullBreath + sleep) / 2 * (needs.Food == 0 || needs.Water == 0 ? 70 : 100) / 100;
    }
}
