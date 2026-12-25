using Terra.Sim.Actions;
using Terra.Sim.Core;

namespace Terra.Sim.Buildings;

/// <summary>
/// The way of a person through the front of a slanted building. The cells are only near to the door, so the body goes through
/// the true door of the model.
/// </summary>
internal static class Doorway
{
    // In millimetres from the front: the step before it, and the first place inside.
    private const int Before = 500;
    private const int Behind = 900;

    // Who only walks by keeps farther off.
    private const int Posts = Stride.Girth;

    // So near to the line through the door, the body does not touch a post.
    private const int Straight = 120;
    private const int Porch = 3_500;

    /// <summary>The place just before the door.</summary>
    public static Position Step(Building building) => building.Walls.Out(building.DoorAside, building.Walls.HalfDeep + Before);

    /// <summary>In the opening itself. Whoever comes out first goes straight on, so no shoulder touches a post.</summary>
    public static bool IsBetweenPosts(Building building, Position at) => building.Walls is var walls && walls.Into(at) is var (aside, ahead)
        && Math.Abs(aside - building.DoorAside) <= Straight && ahead >= walls.HalfDeep && ahead < walls.HalfDeep + Posts;

    /// <summary>On the way between the entrance and the front.</summary>
    public static bool IsAt(Building building, Position at)
    {
        if (building.Slant == null)
        {
            return false;
        }
        var walls = building.Walls;
        var ((aside, ahead), (end, _)) = (walls.Into(at), walls.Into(building.Entrance.Center));
        const int air = 1_400;
        return ahead >= walls.HalfDeep && ahead <= walls.HalfDeep + Porch && aside >= Math.Min(building.DoorAside, end) - air && aside <= Math.Max(building.DoorAside, end) + air;
    }

    /// <summary>The next place of a person who goes in and is still outside.</summary>
    public static Position In(Building building, Position at)
    {
        if (building.Slant == null)
        {
            return building.Door.Center;
        }
        var walls = building.Walls;
        return Math.Abs(walls.Into(at).Aside - building.DoorAside) > Straight ? Step(building) : walls.Out(building.DoorAside, walls.HalfDeep - Behind);
    }

    /// <summary>The next place of a person who is inside and goes out.</summary>
    public static Position Out(Building building, Position at)
    {
        var walls = building.Walls;
        return Math.Abs(walls.Into(at).Aside - building.DoorAside) > Straight ? walls.Out(building.DoorAside, walls.HalfDeep - Behind) : Step(building);
    }
}
