using Terra.Sim.Cities;
using Terra.Sim.Core;

namespace Terra.Sim.Diplomacy;

/// <summary>
/// When a city may speak. All neighbors share the time of the player, so more neighbors bring no more messengers. They
/// come in turns, and the one who was there last waits for the others. A game with one neighbor has no such limit.
/// </summary>
internal static class Rhythm
{
    private const int Day = Calendar.TicksPerDay;

    /// <summary>The city may send a messenger about something that can wait.</summary>
    public static bool IsTurn(World world, int city, int other)
    {
        if (other != Ownership.FirstCity)
        {
            // On the first day, a city thinks only of its own bread and of the player. And its people are home at night.
            return world.Now >= Day && Clock.TimeOfDay(world.Now) <= DiplomacySystem.LastStart
                && Silence(world, relation => relation.From == city && relation.To != Ownership.FirstCity) >= Day
                && Silence(world, relation => relation.From == city && relation.To == other) >= Neighbors(world, city) * Day;
        }
        if (Neighbors(world, Ownership.FirstCity) is var all && all <= 1)
        {
            return true;
        }
        // Food for hungry people never waits for good manners.
        return Market.IsHungry(world, other)
            ? CanInterrupt(world, city, other)
            : Others(world, city, other) >= Day && Silence(world, relation => relation.From == city && relation.To == other) >= all * Day;
    }

    /// <summary>The city may complain. Two neighbors who are angry on the same morning do not come together.</summary>
    public static bool CanInterrupt(World world, int city, int other) => Others(world, city, other) >= Day / 4;

    private static long Others(World world, int city, int other) => Silence(world, relation => relation.From != city && relation.To == other);

    // The time since the last messenger, or a very long time.
    private static long Silence(World world, Func<Relation, bool> isWanted) => world.Now - world.All<Relation>().Select(item => item.Component)
        .Where(relation => relation.LastMessage >= 0 && isWanted(relation)).Select(relation => relation.LastMessage).DefaultIfEmpty(-(long)int.MaxValue).Max();

    // The cities that the computer leads, without this one.
    private static int Neighbors(World world, int city) =>
        Ownership.Cities(world).Count(other => other != city && other != Ownership.FirstCity && Ownership.HasPeople(world, other));
}
