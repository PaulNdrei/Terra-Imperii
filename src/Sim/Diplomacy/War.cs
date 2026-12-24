using Terra.Sim.Cities;
using Terra.Sim.Combat;
using Terra.Sim.Core;
using Terra.Sim.Notices;

namespace Terra.Sim.Diplomacy;

/// <summary>Two cities fight each other. It is the component of its own entity. A <see cref="Raid"/> begins and ends it.</summary>
public sealed record War(int First, int Second, long Since);

public static class Wars
{
    public static bool IsOn(World world, int a, int b)
    {
        foreach (var (_, war) in world.All<War>())
        {
            if ((war.First == a && war.Second == b) || (war.First == b && war.Second == a))
            {
                return true;
            }
        }
        return false;
    }

    internal static void Begin(World world, int a, int b)
    {
        if (!IsOn(world, a, b))
        {
            world.Set(world.Create(), new War(a, b, world.Now));
        }
    }

    internal static void End(World world, int a, int b)
    {
        foreach (var (entity, war) in world.All<War>())
        {
            if ((war.First == a && war.Second == b) || (war.First == b && war.Second == a))
            {
                world.Destroy(entity);
                Duties.StopAttacks(world, a, b);
                Duties.StopAttacks(world, b, a);
            }
        }
    }
}

/// <summary>An attack without a war. It is an incident with a price, and not the start of a war.</summary>
internal static class Incidents
{
    private const int Attack = 12;
    private const int Death = 30;
    private const int Most = 60;

    /// <summary>
    /// The attack of a moment ago goes on. All blows of a group are one attack, also when the first attacker is dead.
    /// </summary>
    public static bool IsGoingOn(World world, int victim, int offender) => Aggressor.IsAny(world, offender, victim)
        || Of(world, victim, offender).Grievance is { Talks: Talks.None } known && world.Now - known.Since < Aggressor.Lasts;

    /// <summary>
    /// Somebody struck a person of the city for no reason, or killed one. The first city has a player, who decides alone what
    /// to feel.
    /// </summary>
    public static void Report(World world, int victim, int offender, Position at, bool isDeath)
    {
        if (victim == Ownership.FirstCity || !world.Has<City>(new(victim)))
        {
            return;
        }
        var (entity, known) = Of(world, victim, offender);
        // Nobody paid for the last attack yet, so this one is too much. A paid one is over.
        var isAgain = known is { Talks: not Talks.Settled };
        var before = isAgain
            ? known!
            : new Grievance(victim, offender, GrievanceCause.Violence, Grievances.ZoneOf(world, victim, at), 0, at, 0, Talks.None, world.Now);
        var points = Math.Min(Most, before.Points + (isDeath ? Death : Attack));
        world.Set(known == null ? world.Create() : entity, before with { At = at, Points = points, Since = world.Now });
        var character = Character.Of(world, victim);
        Relations.Remember(
            world, victim, offender, RelationPart.Trust, isDeath ? RelationCause.Killed : RelationCause.Attacked, character.Bad(isDeath ? 30 : 12), 60);
        Relations.Remember(world, victim, offender, RelationPart.Fear, RelationCause.Threat, isDeath ? 10 : 4, 40);
        if ((isDeath || isAgain) && Relations.Of(world, victim, offender).Stance == Stance.Open)
        {
            Outcomes.Close(world, victim, offender);
        }
    }

    private static (Entity Entity, Grievance Grievance) Of(World world, int victim, int offender) =>
        Grievances.Of(world, victim, offender).FirstOrDefault(item => item.Grievance.Cause == GrievanceCause.Violence);
}
