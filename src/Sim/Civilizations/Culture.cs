using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Terrain;

namespace Terra.Sim.Civilizations;

/// <summary>Says to which civilization a city belongs.</summary>
/// <remarks>
/// A neighbor has it on its own entity. The first city has no entity, so its culture is on the land. An entity of its own
/// would give each person another number, and then the names and the choices of all people would change.
/// </remarks>
public sealed record Culture(Civilization Civilization)
{
    /// <summary>The civilization of a city. A city from an old save has no culture, and it is Roman.</summary>
    public static Civilization Of(World world, int city = Ownership.FirstCity) =>
        Home(world, city) is { } home && world.TryGet<Culture>(home, out var culture) ? culture.Civilization : Civilization.Rome;

    /// <summary>The civilization of a person or of a building, by the city that owns it.</summary>
    public static Civilization OfThing(World world, Entity thing) => Of(world, Ownership.Of(world, thing));

    /// <summary>What the people of a city build, and how.</summary>
    public static PeopleKind PeopleOf(World world, int city = Ownership.FirstCity) => PeopleKinds.Of(Of(world, city));

    /// <summary>A building as the people of the city make it. A building keeps this look also when the city changes.</summary>
    public static Building Plan(World world, BuildingType type, int column, int row, int turn, int city = Ownership.FirstCity) =>
        new(type, column, row, turn) { Builders = Of(world, city) };

    internal static void Settle(World world, Civilization civilization, int city = Ownership.FirstCity) =>
        world.Set(Home(world, city)!.Value, new Culture(civilization));

    private static Entity? Home(World world, int city) =>
        city != Ownership.FirstCity ? new Entity(city) : world.All<Land>() is [var (land, _), ..] ? land : null;
}
