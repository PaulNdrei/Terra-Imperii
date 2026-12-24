using System.Globalization;
using Calendar = Terra.Sim.Core.Calendar;
using Terra.Sim;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using Terra.Sim.Work;

namespace Terra.Measure;

/// <summary>
/// Plays many cities for some years with a good and a careless player, and prints how their people lived. Do it before
/// and after a change of the needs or of the work: deaths come from long walks and late evenings, and no small test
/// shows them.
/// </summary>
internal static class Lives
{
    private const int Look = 50;

    /// <summary>The first year shows a village. The wood of a city is only interesting after it.</summary>
    private const int Beginning = Calendar.TicksPerYear;

    public static void Print(int seeds, int years, bool hasAll, Effort wood, int neighbors)
    {
        Console.WriteLine($"{seeds} cities, {years} years. The numbers of the people are sums, and the others are means of all cities.");
        Console.WriteLine();
        Console.WriteLine("| Player | City | People | Came | Born | Left | Hunger | Thirst | Cold | Most logs | Mean logs | Oldest pile, days | Oldest of all | Days with little food, % | Farmers then, % |");
        Console.WriteLine("| --- | --- | --: | --: | --: | --: | --: | --: | --: | --: | --: | --: | --: | --: | --: |");
        foreach (var isGood in (bool[])[true, false])
        {
            var lives = Enumerable.Range(1, seeds).AsParallel().AsOrdered().Select(seed => Play((ulong)seed, years, isGood, wood, neighbors)).ToArray();
            var player = isGood ? "good" : "careless";
            Row(player, "own", [.. lives.Select(item => item.Own)]);
            Row(player, "neighbors", [.. lives.SelectMany(item => item.Others)]);
            for (var i = 0; hasAll && i < lives.Length; i++)
            {
                Row(player, $"seed {i + 1}", [lives[i].Own]);
                foreach (var other in lives[i].Others)
                {
                    Row(player, $"neighbor {i + 1}", [other]);
                }
            }
        }
    }

    private static (Life Own, Life[] Others) Play(ulong seed, int years, bool isGood, Effort wood, int neighbors)
    {
        var world = NewGame.Create(GameChoices.Land(seed) with { Neighbors = [.. Enumerable.Repeat(Civilization.Rome, neighbors)] }, GameRules.Systems());
        var player = new Player(isGood);
        if (wood != Effort.Normal)
        {
            OrderSystem.Give(world, new ChooseEffort(BuildingType.WoodCamp, wood));
        }
        var own = new Life(Ownership.FirstCity);
        Life[] others = [.. world.All<City>().Select(item => new Life(item.Entity.Id))];
        while (world.Now < (long)years * Calendar.TicksPerYear)
        {
            player.Tick(world);
            world.Tick();
            if (world.Now % Look == 0)
            {
                own.See(world);
                foreach (var other in others)
                {
                    other.See(world);
                }
            }
        }
        return (own, others);
    }

    private static void Row(string player, string city, Life[] lives)
    {
        string Mean(Func<Life, double> of, string format = "0") => lives.Length == 0 ? "" : lives.Average(of).ToString(format, CultureInfo.InvariantCulture);
        int Sum(Func<CityLog, int> of) => lives.Sum(life => of(life.Log));
        var places = lives.Sum(life => life.FarmPlaces);
        Console.WriteLine($"| {player} | {city} | {lives.Sum(life => life.People)} | {Sum(log => log.Arrived)} | {Sum(log => log.Born)} | {Sum(log => log.Left)} | "
            + $"{Sum(log => log.DiedOfHunger)} | {Sum(log => log.DiedOfThirst)} | {Sum(log => log.DiedOfCold)} | {Mean(life => life.MostLogs)} | {Mean(life => life.MeanLogs)} | "
            + $"{Mean(life => life.OldestPile / (double)Calendar.TicksPerDay, "0.0")} | {lives.Select(life => life.OldestPile / (double)Calendar.TicksPerDay).DefaultIfEmpty(0).Max().ToString("0.0", CultureInfo.InvariantCulture)} | {Mean(life => life.HungryShare)} | {(places == 0 ? "" : $"{lives.Sum(life => life.Farmers) * 100 / places}")} |");
    }

    /// <summary>What the program saw of one city.</summary>
    private sealed class Life(int city)
    {
        private const int LittleFood = 250;
        private long _looks;
        private long _logs;
        private long _all;
        private long _hungry;

        public CityLog Log { get; private set; } = new(0, 0, 0, 0, 0, 0, 0);

        public int People { get; private set; }

        public int MostLogs { get; private set; }

        public long OldestPile { get; private set; }

        public double MeanLogs => _logs / (double)Math.Max(1, _looks);

        public double HungryShare => _hungry * 100.0 / Math.Max(1, _all);

        /// <summary>The farmers on the days with little food, and the places on the farms then.</summary>
        public long Farmers { get; private set; }

        public long FarmPlaces { get; private set; }

        public void See(World world)
        {
            Log = CityLog.Of(world, city);
            People = Ownership.All<Needs>(world, city).Count;
            if (People == 0)
            {
                return;
            }
            _all++;
            if (world.Now > Beginning)
            {
                var logs = Pantry.Wood(world, city) - Ownership.All<Site>(world, city).Sum(item => Storage.Room(world, item.Entity, Good.Wood));
                _looks++;
                _logs += logs;
                MostLogs = Math.Max(MostLogs, logs);
            }
            OldestPile = Math.Max(OldestPile, Ownership.All<Pile>(world, city).Select(item => world.Now - item.Component.Since).DefaultIfEmpty(0).Max());
            if (Pantry.FoodDays(world, 0, city) >= LittleFood)
            {
                return;
            }
            _hungry++;
            if (Clock.IsWinter(world.Now))
            {
                return;
            }
            foreach (var (farm, building) in Ownership.All<Building>(world, city))
            {
                if (building.Type == BuildingType.Farm && Storage.IsReady(world, farm))
                {
                    FarmPlaces += building.Kind.Jobs;
                    Farmers += HireSystem.Workers(world, farm).Count;
                }
            }
        }
    }
}
