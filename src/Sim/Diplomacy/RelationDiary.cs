using Terra.Sim.Cities;
using Terra.Sim.Core;

namespace Terra.Sim.Diplomacy;

/// <summary>A relation at one moment.</summary>
public sealed record RelationMark(int Trust, int Fear, int Trade, int Grievances);

/// <summary>A list with a text of its own, so that the state hash sees it.</summary>
public sealed class RelationMarks(IEnumerable<RelationMark> items)
{
    // An array, because a save can keep it.
    private readonly RelationMark[] _items = [.. items];

    public IReadOnlyList<RelationMark> Items => _items;

    public override string ToString() => string.Join(' ', Items);
}

/// <summary>What one city felt about another one in the last days. It is the component of its own entity.</summary>
public sealed record RelationPast(int From, int To, RelationMarks Marks);

/// <summary>Writes down each relation four times in a day, so that the player can see if it gets better.</summary>
public sealed class RelationDiary : ISystem
{
    /// <summary>The marks in one day.</summary>
    public const int PerDay = 4;

    /// <summary>Four days.</summary>
    public const int Most = 4 * PerDay;

    /// <summary>The oldest mark comes first.</summary>
    public static IReadOnlyList<RelationMark> Of(World world, int from, int to) => Find(world, from, to).Past?.Marks.Items ?? [];

    public void Tick(World world)
    {
        if (world.Now % (Calendar.TicksPerDay / PerDay) != 0)
        {
            return;
        }
        const int to = Ownership.FirstCity;
        foreach (var (city, _) in world.All<City>())
        {
            var now = Relations.Of(world, city.Id, to);
            var (entity, past) = Find(world, city.Id, to);
            var mark = new RelationMark(now.Trust, now.Fear, now.Trade, Grievances.Total(world, city.Id, to));
            world.Set(past is null ? world.Create() : entity, new RelationPast(city.Id, to, new([.. (past?.Marks.Items ?? []).Append(mark).TakeLast(Most)])));
        }
    }

    private static (Entity Entity, RelationPast? Past) Find(World world, int from, int to) =>
        world.All<RelationPast>().FirstOrDefault(item => item.Component.From == from && item.Component.To == to);
}
