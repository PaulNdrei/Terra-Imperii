using Terra.Sim.Actions;
using Terra.Sim.Borders;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Forests;
using Terra.Sim.Goods;
using Terra.Sim.History;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;

namespace Terra.Sim.Work;

/// <summary>
/// The wood that the people of a camp can reach. It is an estimate and changes nothing in the world. A tree that several
/// camps share counts in parts.
/// </summary>
/// <param name="Logs">The logs of the trees that stand now.</param>
/// <param name="Soon">The logs of the young trees that are ready in one year.</param>
/// <param name="Yearly">What one camp of the city cuts in a year.</param>
public sealed record WoodSupply(int Logs, int Soon, int Yearly)
{
    /// <summary>A cut tree is back after about so many years, so such a wood gives as much as it loses.</summary>
    public const int ComesBack = 5;

    /// <summary>For how many years it lasts, in tenths.</summary>
    public int Tenths => (int)Math.Min(1_000, (Logs + Soon) * 10L / Yearly);

    public bool IsLasting => Tenths >= 10 * ComesBack;
}

/// <summary>Counts the wood around a camp or around the plan of one.</summary>
public sealed class WoodNear(Ways ways)
{
    /// <summary>
    /// What a camp cuts in a usual year. It is the mean of the camps of 60 played cities. A city with a year of its own
    /// history has a better number.
    /// </summary>
    internal const int UsualYear = 60;

    private readonly TreeMap _trees = new();
    private readonly KnownBorders _borders = new();

    /// <param name="world">The world.</param>
    /// <param name="camp">The camp, or the plan of one.</param>
    /// <param name="city">The city of its people.</param>
    /// <param name="self">The entity of a camp that stands already.</param>
    public WoodSupply Of(World world, Building camp, int city, Entity self = default)
    {
        var door = camp.Entrance;
        var isFree = Woods.FreeFor(world, city, Cell.Of(camp.Middle), _borders);
        var isInReach = ways.Around(world, [door], Woods.Farthest);
        Cell[] others = [.. Ownership.All<Building>(world, city).Where(item => item.Component.Role == Role.Wood && item.Entity != self)
            .Select(item => item.Component.Entrance).Where(other => Apart(other, door) <= 2 * Woods.Farthest)];
        bool Has(Cell cell) => Woods.MayReach(cell, door) && isFree(cell) && isInReach(cell);
        int Part(Cell cell, int logs) => logs * 100 / (1 + others.Count(other => Woods.MayReach(cell, other)));

        var (now, soon) = (0, 0);
        foreach (var (tree, cell) in _trees.Read(world))
        {
            now += Has(cell) ? Part(cell, Timber.Logs(world.Get<Tree>(tree))) : 0;
        }
        foreach (var (entity, young) in world.All<Sapling>())
        {
            var cell = Cell.Of(world.Get<Position>(entity));
            if (Woods.MayReach(cell, door) && young.Grown(world.Now + Calendar.TicksPerYear) == 1000 && Reach.Goal(world, entity) is var beside && Has(beside))
            {
                soon += Part(beside, Timber.Logs(new(young.Kind, young.SizePermille, young.Turn)));
            }
        }
        return new(now / 100, soon / 100, Yearly(world, city));
    }

    // A year of the city itself is better than the usual one. A city with much wood stops its camps for a while, so the
    // number never gets very small.
    private static int Yearly(World world, int city)
    {
        var year = city == Ownership.FirstCity && CityHistory.Of(world)?.Samples.Items is { Count: > 0 } samples
            ? samples.LastOrDefault(sample => sample.At <= world.Now - Calendar.TicksPerYear) : null;
        var camps = Ownership.All<Building>(world, city).Count(item => item.Component.Role == Role.Wood && Buildings.Storage.IsReady(world, item.Entity));
        return year is null || camps == 0 ? UsualYear
            : Math.Clamp((GoodsLog.Of(world).Made[Good.Wood] - year.Goods.Made[Good.Wood]) / camps, UsualYear / 2, UsualYear * 3);
    }

    private static int Apart(Cell a, Cell b) => 10 * Math.Max(Math.Abs(a.C - b.C), Math.Abs(a.R - b.R));
}
