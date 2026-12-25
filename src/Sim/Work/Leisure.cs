using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Homes;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;

namespace Terra.Sim.Work;

/// <summary>A person with nothing to do stands, or walks a little near the own home or the closest one. Children do this too.</summary>
internal static class Leisure
{
    private const int Around = 12_000;

    // Cells. Who stands nearer to an entrance is in the way of all who go in and out.
    private const int FromDoor = 2;

    // Who is in the way looks so many times for another place.
    private const int Tries = 8;

    public static void Start(World world, Ways ways, Entity person)
    {
        var at = world.Get<Position>(person);
        var tries = IsBeforeDoor(world, Cell.Of(at)) ? Tries : world.Random.Next(3) == 0 ? 1 : 0;
        for (var i = 0; i < tries; i++)
        {
            var center = OwnHome(world, person) ?? Home(world, Ownership.Of(world, person), at) ?? at;
            var place = new Position(
                center.X + world.Random.Next((2 * Around) + 1) - Around,
                center.Z + world.Random.Next((2 * Around) + 1) - Around);
            if (ActionRules.Check(world, person, Act.WalkTo(place)) == Refusal.None && !IsBeforeDoor(world, Cell.Of(place))
                && ways.CanReach(world, Cell.Of(at), Cell.Of(place)))
            {
                ActionRules.Start(world, person, Act.WalkTo(place));
                return;
            }
        }
        ActionRules.Start(world, person, Act.Wait(20 + world.Random.Next(40)));
    }

    private static bool IsBeforeDoor(World world, Cell at)
    {
        foreach (var (_, building) in world.All<Building>())
        {
            if (!building.Kind.Open && Math.Abs(building.Entrance.C - at.C) < FromDoor && Math.Abs(building.Entrance.R - at.R) < FromDoor)
            {
                return true;
            }
        }
        return false;
    }

    private static Position? OwnHome(World world, Entity person) =>
        world.TryGet<Resident>(person, out var resident) && world.TryGet<Building>(new(resident.Home), out var home)
            ? home.Entrance.Center
            : null;

    private static Position? Home(World world, int city, Position at)
    {
        Position? best = null;
        var nearest = int.MaxValue;
        foreach (var (_, building) in Ownership.All<Building>(world, city))
        {
            var home = building.Entrance.Center;
            var apart = Math.Abs(home.X - at.X) + Math.Abs(home.Z - at.Z);
            if (building.Type == BuildingType.Hut && apart < nearest)
            {
                (best, nearest) = (home, apart);
            }
        }
        return best;
    }
}
