using Terra.Measure;
using Terra.Sim;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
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
        var decisions = new List<Watch>();
        var systems = GameRules.Systems(KnowledgeRules.IsOn, city => city == Ownership.FirstCity ? first : second).Select(system =>
        {
            if (system is not (MayorSystem or DiplomacySystem))
            {
                return system;
            }
            var watch = Watch.Of(system);
            watch.IsOn = true;
            decisions.Add(watch);
            return watch;
        }).ToArray();
        var world = NewGame.Create(land, systems, hasNeighbor: true);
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
            land, [.. watches.Select((watch, place) => watch.Tell((place == 0 ? first : second).Name, land))], wars.Tell(),
            decisions.Sum(watch => watch.MeanTime), decisions.Max(watch => watch.Time(1_000)));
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
        Parallel.For(0, plan.Length, new ParallelOptions { MaxDegreeOfParallelism = Environment.ProcessorCount }, i =>
            games[i] = Play(plan[i].Land, plan[i].First, plan[i].Second, years));
        return [.. games.OfType<Game>()];
    }
}
