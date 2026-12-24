using Terra.Sim.Civilizations.Peoples;
using Terra.Sim.Goods;

namespace Terra.Sim.Civilizations;

/// <summary>The table of the peoples.</summary>
public static class PeopleKinds
{
    // One place for each value of the byte, because each building asks here many times in a tick.
    private static readonly PeopleKind?[] All = new PeopleKind?[byte.MaxValue + 1];

    static PeopleKinds()
    {
        Add(Civilization.Rome, Rome.Kind);
        Add(Civilization.Egypt, Egypt.Kind);
    }

    /// <summary>All peoples, in the order of their numbers.</summary>
    internal static IEnumerable<PeopleKind> Known => All.OfType<PeopleKind>();

    public static PeopleKind Of(Civilization civilization) => All[(byte)civilization]
        ?? throw new ArgumentOutOfRangeException(nameof(civilization), civilization, "It has no table of buildings.");

    /// <summary>A test adds a people of its own here, with a number that no real one has.</summary>
    internal static void Add(Civilization civilization, PeopleKind kind)
    {
        kind.Grow(GoodKinds.CropOf(civilization));
        All[(byte)civilization] = kind;
    }
}
