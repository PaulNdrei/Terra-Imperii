using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Terrain;

namespace Terra.Sim.History;

/// <summary>
/// What the first city was like, from its first day until now. The first city has no entity,
/// so it is a component of the land. Then no number of another entity changes.
/// </summary>
public sealed record CityHistory(Samples Samples, Marks Marks)
{
    /// <summary>The ticks between two samples: a quarter of a day.</summary>
    public const int Interval = Calendar.TicksPerDay / 4;

    /// <summary>The history, or null before the first tick.</summary>
    public static CityHistory? Of(World world) => world.All<CityHistory>() is [var item, ..] ? item.Component : null;

    /// <summary>A building is ready. Roads grow cell by cell, so they are no event.</summary>
    internal static void Built(World world, int city, Building building)
    {
        if (city == Ownership.FirstCity && !BuildingKinds.IsOpen(building.Type))
        {
            Add(world, new Mark(MarkKind.Built, world.Now, world.Now, building.Type, 1, Culture.DesignOf(world, building).People));
        }
    }

    internal static void Add(World world, Mark mark) => Change(world, history => history with { Marks = history.Marks.With(mark) });

    internal static void Add(World world, Sample sample) => Change(world, history => history with { Samples = history.Samples.With(sample) });

    /// <summary>The entity that keeps the history and the count of the goods.</summary>
    internal static Entity Keeper(World world) =>
        world.All<Land>() is [var land, ..] ? land.Entity : throw new InvalidOperationException("A city needs land.");

    private static void Change(World world, Func<CityHistory, CityHistory> change)
    {
        world.Set(Keeper(world), change(Of(world) ?? new(Samples.None, Marks.None)));
    }
}
