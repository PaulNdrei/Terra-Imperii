using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Sight;
using Terra.Sim.Terrain.Generation;
using Terra.Sim.Terrain.Maps;
using Terra.Sim.Water;

namespace Terra.Sim.Terrain;

public static class NewGame
{
    /// <summary>The names of the maps of real places, for <see cref="GameChoices.Place"/>.</summary>
    public static IReadOnlyList<string> Maps => RealMap.Names;

    /// <summary>The length of one side of a land in millimetres. The name of a real place, or nothing for a new land.</summary>
    public static int SideOf(string place) => (place.Length == 0 ? LandDraft.Side : RealMap.Load(place).Columns) * Land.CellSize;

    /// <summary>The name of the real place that this land shows, or null. A game from before the choices does not know it.</summary>
    public static string? MapOf(Land land) => RealMap.NameOf(land);

    /// <summary>
    /// A world with its land and its first village, and with a neighbor if somebody chose one. The choices decide all of
    /// it. A land with no good second place has no neighbor.
    /// </summary>
    public static World Create(GameChoices choices, IReadOnlyList<ISystem> systems)
    {
        var place = choices.Place.Length > 0 ? RealMap.Load(choices.Place) : null;
        var seed = place is not null && choices.Number == 0 ? place.Seed : choices.Number;
        var world = new World(seed, systems);
        if (place is not null)
        {
            LandGenerator.Fill(world, place);
        }
        else
        {
            LandGenerator.Fill(world, seed);
        }
        world.Set(world.All<Land>()[0].Entity, choices);
        world.Set(world.All<Land>()[0].Entity, Climate.For(place is null ? null : choices.Place, seed));
        Culture.Settle(world, choices.People);
        Village.Settle(world, seed);
        if (choices.Neighbor is { } neighbor && NeighborSite.Find(world) is { } site)
        {
            var city = world.Create();
            world.Set(city, new City(NeighborSite.Name(PeopleKinds.Of(neighbor), seed), site));
            world.Set(city, Character.Create(seed).With(choices.NeighborTrait));
            world.Set(city, new Leadership(choices.NeighborSkill));
            Culture.Settle(world, neighbor, city.Id);
            Village.Settle(world, seed, city.Id);
        }
        Sights.Begin(world, choices.Vision);
        return world;
    }
}
