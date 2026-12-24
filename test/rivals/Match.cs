using System.Collections.Concurrent;
using Terra.Sim;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Knowledge;
using Terra.Sim.Terrain;

namespace Terra.Rivals;

/// <summary>Plays whole games with no screen, where a mayor leads every city.</summary>
internal static class Match
{
    /// <summary>A traveller or a site lasts much longer than these ticks.</summary>
    private const int Look = 10;

    /// <summary>One game, or null when the land has no place for a second city.</summary>
    public static Game? Play(ulong land, Mayor first, Mayor second, int years, Action<World>? atTheEnd = null)
    {
        var clock = new DecisionClock(first, second);
        ISystem[] systems = [.. GameRules.Systems(KnowledgeRules.IsOn, clock.Leader).Select(clock.Of)];
        var world = NewGame.Create(GameChoices.Land(land) with { Neighbors = [Civilization.Rome] }, systems);
        var cities = Ownership.Cities(world);
        if (cities.Count < 2)
        {
            return null;
        }
        var watches = cities.Select((city, place) => new CityWatch(world, city, place)).ToArray();
        var wars = new WarWatch(world, cities);
        for (var i = 1; i <= years * Calendar.TicksPerYear; i++)
        {
            world.Tick();
            if (i % Look == 0)
            {
                wars.Look();
                foreach (var watch in watches)
                {
                    watch.Look();
                }
            }
        }
        atTheEnd?.Invoke(world);
        return new(
            land, [.. watches.Select((watch, place) => watch.Tell((place == 0 ? first : second).Name, land) with
            {
                DecisionTime = clock.Tell(place).Mean,
                SlowestDecision = clock.Tell(place).Slowest,
            })], wars.Tell());
    }

    /// <summary>
    /// Every land with these two mayors, on all cores. Two different ones play each land two times, with the places
    /// changed. For one mayor against itself, the second game would be the same one again.
    /// </summary>
    public static Game[] PlayAll(IReadOnlyList<ulong> lands, Mayor one, Mayor other, int years)
    {
        (ulong Land, Mayor First, Mayor Second)[] plan = [.. lands.SelectMany(land =>
            one == other ? [(land, one, one)] : new[] { (land, one, other), (land, other, one) })];
        // The order of the results is the one of the plan, whichever core is ready first.
        var games = new Game?[plan.Length];
        // Each core takes one game at a time. In groups, the last core still plays two games when the others are ready.
        var turns = Partitioner.Create(Enumerable.Range(0, plan.Length), EnumerablePartitionerOptions.NoBuffering);
        Parallel.ForEach(turns, new ParallelOptions { MaxDegreeOfParallelism = Environment.ProcessorCount }, i =>
            games[i] = Play(plan[i].Land, plan[i].First, plan[i].Second, years));
        return [.. games.OfType<Game>()];
    }
}
