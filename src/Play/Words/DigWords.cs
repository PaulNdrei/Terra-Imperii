using Terra.Play.Cities;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Deposits;
using Terra.Sim.Goods;
using Terra.Sim.History;

namespace Terra.Play.Words;

/// <summary>What the ground gives: how rich a place is, what is left, and for how long.</summary>
public static class DigWords
{
    // In percent of the usual speed.
    private const int Good = 90;
    private const int Rich = 115;

    /// <summary>The place in one line, for a plan and for a building, or null for a building that does not dig.</summary>
    public static string? Ground(World world, Texts texts, Building building)
    {
        if (building.Kind.Digs == Sim.Goods.Good.None)
        {
            return null;
        }
        var pace = Digging.Pace(world, building);
        return texts[pace < Good ? "dig.poor" : pace < Rich ? "dig.good" : "dig.rich", pace];
    }

    /// <summary>What is left under the place, and for how many years at the speed of the last year. It is null when nothing can end.</summary>
    public static string? Left(World world, Texts texts, Building building)
    {
        if (Digging.Under(world, building) is not (_, var deposit) || Digging.IsEndless(world))
        {
            return null;
        }
        var units = texts[$"units.{deposit.Good}", deposit.Left];
        return deposit.Left == 0 ? texts["dig.empty"]
            : Years(world, deposit) is not { } years ? texts["dig.left", units]
            : years < 1 ? texts["dig.left-short", units]
            : texts["dig.left-years", units, texts["dig.years", years]];
    }

    /// <summary>Where the next zone is, or that there is none.</summary>
    internal static string Next(World world, Texts texts, Deposit deposit)
    {
        if (Digging.NextTo(world, deposit) is not { } next)
        {
            return texts["dig.no-next"];
        }
        var metres = Math.Max(10, (Digging.Apart(deposit.Heart, next.Heart) + 5) / 10 * 10);
        return texts["dig.next", metres, texts[$"way.{Way(deposit.Heart, next.Heart)}"]];
    }

    /// <summary>One of eight directions, such as "NorthEast".</summary>
    public static string Way(Position from, Position to)
    {
        long east = to.X - from.X;
        long south = to.Z - from.Z;
        var down = Math.Abs(south) * 5 < Math.Abs(east) * 2 ? "" : south > 0 ? "South" : "North";
        var across = Math.Abs(east) * 5 < Math.Abs(south) * 2 ? "" : east > 0 ? "East" : "West";
        return down + across;
    }

    // The city takes from all its zones together, so each one gets its part. In the first day, nobody can say it.
    private static int? Years(World world, Deposit deposit)
    {
        if (CityHistory.Of(world)?.Samples.Items is not { Count: > 0 } samples)
        {
            return null;
        }
        var now = GoodsLog.Of(world).Made[deposit.Good];
        var before = samples.Where(sample => sample.At >= world.Now - Calendar.TicksPerYear).MinBy(sample => sample.At);
        if (before is null || world.Now - before.At < Calendar.TicksPerDay || now <= before.Goods.Made[deposit.Good])
        {
            return null;
        }
        var zones = world.Ours<Building>().Where(item => item.Component.Kind.Digs == deposit.Good)
            .Select(item => Digging.Under(world, item.Component)?.Deposit).Where(zone => zone is { Left: > 0 }).Select(zone => zone!.Zone).Distinct().Count();
        var inAYear = (now - before.Goods.Made[deposit.Good]) * (long)Calendar.TicksPerYear / (world.Now - before.At);
        return (int)(deposit.Left * (long)Math.Max(1, zones) / Math.Max(1, inAYear));
    }
}
